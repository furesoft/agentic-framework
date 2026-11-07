using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;
using NuGet.Versioning;

namespace AvaloniaAgentWorkspace.Core.Plugins.Marketplace;

/// <summary>
/// Downloads plugin packages from the public NuGet feed and extracts them below
/// <c>{DataDirectory}/plugins/{id}/{version}</c>.
/// </summary>
/// <remarks>
/// Extraction happens in a staging directory next to the target and is moved into place
/// afterwards, so an interrupted download never leaves a half-extracted version behind that later
/// looks installed.
/// </remarks>
public sealed class PluginPackageManager : IPluginPackageManager
{
    /// <summary>Folder below the data directory that holds installed plugins.</summary>
    public const string PluginsFolderName = "plugins";

    private const string PackageFileName = "package.nupkg";
    private const string AssemblySearchPattern = "*.dll";

    private readonly IAppSettingsService _settingsService;
    private readonly ILogger<PluginPackageManager> _logger;
    private readonly SourceRepository _repository;

    /// <summary>Creates a manager that installs from the public NuGet feed.</summary>
    /// <param name="settingsService">Provides the data directory used for installed plugins.</param>
    /// <param name="logger">Receives diagnostics for failed downloads and deletions.</param>
    public PluginPackageManager(
        IAppSettingsService settingsService,
        ILogger<PluginPackageManager> logger)
    {
        ArgumentNullException.ThrowIfNull(settingsService);
        ArgumentNullException.ThrowIfNull(logger);

        _settingsService = settingsService;
        _logger = logger;
        _repository = Repository.Factory.GetCoreV3(DynamicPluginLoader.DefaultSourceUrl);
    }

    /// <inheritdoc />
    public string PluginsDirectory =>
        Path.Combine(
            AppSettingsPaths.ResolveDataDirectory(_settingsService.Current),
            PluginsFolderName);

    /// <inheritdoc />
    public string GetInstallDirectory(string packageId, string version)
    {
        var packageFolder = ToFolderName(packageId, nameof(packageId));
        var versionFolder = ToFolderName(version, nameof(version));

        return Path.Combine(PluginsDirectory, packageFolder, versionFolder);
    }

    /// <inheritdoc />
    public bool IsInstalled(string packageId, string version)
    {
        var installDirectory = GetInstallDirectory(packageId, version);

        return Directory.Exists(installDirectory)
            && FindAssemblies(installDirectory).Count > 0;
    }

    /// <inheritdoc />
    public IReadOnlyList<InstalledPluginPackage> GetInstalledPackages()
    {
        var pluginsDirectory = PluginsDirectory;
        if (!Directory.Exists(pluginsDirectory))
        {
            return [];
        }

        var packages = new List<InstalledPluginPackage>();
        foreach (var packageDirectory in Directory.EnumerateDirectories(pluginsDirectory))
        {
            foreach (var versionDirectory in Directory.EnumerateDirectories(packageDirectory))
            {
                var assemblies = FindAssemblies(versionDirectory);
                if (assemblies.Count == 0)
                {
                    continue;
                }

                packages.Add(new InstalledPluginPackage
                {
                    PackageId = Path.GetFileName(packageDirectory),
                    Version = Path.GetFileName(versionDirectory),
                    InstallDirectory = versionDirectory,
                    AssemblyPaths = assemblies,
                });
            }
        }

        return packages;
    }

    /// <inheritdoc />
    public async Task<InstalledPluginPackage> InstallAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        var installDirectory = GetInstallDirectory(packageId, version);

        if (!NuGetVersion.TryParse(version.Trim(), out var parsedVersion))
        {
            throw new ArgumentException(
                $"'{version}' is not a valid NuGet version.",
                nameof(version));
        }

        if (IsInstalled(packageId, version))
        {
            return CreateResult(packageId, version, installDirectory);
        }

        var parentDirectory = Path.GetDirectoryName(installDirectory)
            ?? throw new InvalidOperationException(
                $"Cannot determine the parent directory of '{installDirectory}'.");

        Directory.CreateDirectory(parentDirectory);
        var stagingDirectory = Path.Combine(
            parentDirectory,
            $"{Path.GetFileName(installDirectory)}.staging-{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(stagingDirectory);
            await DownloadAndExtractAsync(
                packageId.Trim(),
                parsedVersion,
                stagingDirectory,
                cancellationToken).ConfigureAwait(false);

            if (Directory.Exists(installDirectory))
            {
                Directory.Delete(installDirectory, recursive: true);
            }

            Directory.Move(stagingDirectory, installDirectory);
        }
        catch
        {
            TryDeleteDirectory(stagingDirectory);
            throw;
        }

        _logger.LogInformation(
            "Installed plugin package {PackageId} {Version} into {Directory}.",
            packageId,
            parsedVersion.ToNormalizedString(),
            installDirectory);

        return CreateResult(packageId, version, installDirectory);
    }

    /// <inheritdoc />
    public Task<bool> UninstallAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var installDirectory = GetInstallDirectory(packageId, version);
        if (!Directory.Exists(installDirectory))
        {
            return Task.FromResult(false);
        }

        try
        {
            Directory.Delete(installDirectory, recursive: true);

            var packageDirectory = Path.GetDirectoryName(installDirectory);
            if (packageDirectory is not null
                && Directory.Exists(packageDirectory)
                && !Directory.EnumerateFileSystemEntries(packageDirectory).Any())
            {
                Directory.Delete(packageDirectory);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(
                ex,
                "Could not delete installed plugin package {PackageId} {Version} from {Directory}.",
                packageId,
                version,
                installDirectory);

            return Task.FromResult(false);
        }

        return Task.FromResult(true);
    }

    private async Task DownloadAndExtractAsync(
        string packageId,
        NuGetVersion version,
        string stagingDirectory,
        CancellationToken cancellationToken)
    {
        var packageFile = Path.Combine(stagingDirectory, PackageFileName);

        var resource = await _repository
            .GetResourceAsync<FindPackageByIdResource>(cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException(
                $"The feed at '{DynamicPluginLoader.DefaultSourceUrl}' provides no download resource.");

        using (var cacheContext = new SourceCacheContext())
        using (var packageStream = File.Create(packageFile))
        {
            var downloaded = await resource.CopyNupkgToStreamAsync(
                    packageId,
                    version,
                    packageStream,
                    cacheContext,
                    NuGet.Common.NullLogger.Instance,
                    cancellationToken)
                .ConfigureAwait(false);

            if (!downloaded)
            {
                throw new InvalidOperationException(
                    $"Package '{packageId}' in version '{version.ToNormalizedString()}' is not available on the feed.");
            }
        }

        ZipFile.ExtractToDirectory(packageFile, stagingDirectory, overwriteFiles: true);
        File.Delete(packageFile);
    }

    private InstalledPluginPackage CreateResult(
        string packageId,
        string version,
        string installDirectory)
    {
        return new InstalledPluginPackage
        {
            PackageId = Path.GetFileName(Path.GetDirectoryName(installDirectory) ?? packageId),
            Version = Path.GetFileName(installDirectory),
            InstallDirectory = installDirectory,
            AssemblyPaths = FindAssemblies(installDirectory),
        };
    }

    private static IReadOnlyList<string> FindAssemblies(string installDirectory)
    {
        if (!Directory.Exists(installDirectory))
        {
            return [];
        }

        return Directory
            .EnumerateFiles(installDirectory, AssemblySearchPattern, SearchOption.AllDirectories)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string ToFolderName(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);

        var folderName = value.Trim().ToLowerInvariant();
        if (folderName is "." or ".."
            || folderName.Contains("..", StringComparison.Ordinal)
            || folderName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new ArgumentException(
                $"'{value}' cannot be used as a plugin directory name.",
                parameterName);
        }

        return folderName;
    }

    private void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not clean up staging directory {Directory}.", directory);
        }
    }
}
