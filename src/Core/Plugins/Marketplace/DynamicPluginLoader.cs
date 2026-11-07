using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;

namespace AvaloniaAgentWorkspace.Core.Plugins.Marketplace;

/// <summary>
/// Discovers agent-workspace plugins on a NuGet v3 feed. This stage of the plugin phase covers the
/// search side of the <see cref="INuGetPluginLoader"/> contract; downloading, MEF composition and
/// unloading are added by the follow-up tasks of the plugin phase.
/// </summary>
public sealed class DynamicPluginLoader : INuGetPluginLoader
{
    /// <summary>The public NuGet v3 feed used for plugin discovery.</summary>
    public const string DefaultSourceUrl = "https://api.nuget.org/v3/index.json";

    /// <summary>Folder below the data directory that holds installed plugins.</summary>
    public const string PluginsFolderName = "plugins";

    private readonly IAppSettingsService _settingsService;
    private readonly ILogger<DynamicPluginLoader> _logger;
    private readonly SourceRepository _repository;

    /// <summary>Creates a loader that searches the public NuGet feed.</summary>
    /// <param name="settingsService">Provides the data directory used for installed plugins.</param>
    /// <param name="logger">Receives diagnostics for failed feed requests.</param>
    public DynamicPluginLoader(
        IAppSettingsService settingsService,
        ILogger<DynamicPluginLoader> logger)
    {
        ArgumentNullException.ThrowIfNull(settingsService);
        ArgumentNullException.ThrowIfNull(logger);

        _settingsService = settingsService;
        _logger = logger;
        _repository = Repository.Factory.GetCoreV3(DefaultSourceUrl);
    }

    /// <inheritdoc />
    public string PluginsDirectory =>
        Path.Combine(
            AppSettingsPaths.ResolveDataDirectory(_settingsService.Current),
            PluginsFolderName);

    /// <inheritdoc />
    public IReadOnlyList<LoadedNuGetPlugin> LoadedPlugins => [];

    /// <inheritdoc />
    /// <remarks>
    /// Declared with explicit accessors: nothing is loaded yet, and an unused field-like event
    /// would raise CS0067.
    /// </remarks>
    public event EventHandler? LoadedPluginsChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<NuGetPluginPackage>> SearchAsync(
        string query,
        int skip = 0,
        int take = 20,
        bool includePrerelease = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegative(take);

        if (take == 0)
        {
            return [];
        }

        var trimmed = query.Trim();

        try
        {
            var searchResource = await _repository
                .GetResourceAsync<PackageSearchResource>(cancellationToken)
                .ConfigureAwait(false);

            if (searchResource is null)
            {
                _logger.LogWarning(
                    "The NuGet feed does not expose a package search resource; returning no results.");

                return [];
            }

            var filter = new SearchFilter(includePrerelease)
            {
                IncludeDelisted = false,
            };

            var results = await searchResource
                .SearchAsync(trimmed, filter, skip, take, NuGet.Common.NullLogger.Instance, cancellationToken)
                .ConfigureAwait(false);

            return results
                .Select(Map)
                .ToArray();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            // A feed that is unreachable must not take the app down: the marketplace simply
            // shows no results.
            _logger.LogWarning(
                exception,
                "NuGet search for '{Query}' failed; returning no results.",
                trimmed);

            return [];
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetVersionsAsync(
        string packageId,
        bool includePrerelease = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        try
        {
            var findResource = await _repository
                .GetResourceAsync<FindPackageByIdResource>(cancellationToken)
                .ConfigureAwait(false);

            if (findResource is null)
            {
                _logger.LogWarning(
                    "The NuGet feed does not expose a package lookup resource; returning no versions.");

                return [];
            }

            var versions = await findResource
                .GetAllVersionsAsync(
                    packageId,
                    new SourceCacheContext(),
                    NuGet.Common.NullLogger.Instance,
                    cancellationToken)
                .ConfigureAwait(false);

            return versions
                .Where(version => includePrerelease || !version.IsPrerelease)
                .OrderByDescending(version => version)
                .Select(version => version.ToNormalizedString())
                .ToArray();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                exception,
                "Reading NuGet versions for '{PackageId}' failed; returning no versions.",
                packageId);

            return [];
        }
    }

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">
    /// Downloading and composing packages is not part of the search stage yet.
    /// </exception>
    public Task<LoadedNuGetPlugin> LoadAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        throw new NotSupportedException(
            "Loading NuGet plugins requires the download and MEF composition stage, which is not implemented yet.");
    }

    /// <inheritdoc />
    public Task<bool> UnloadAsync(string packageId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task<bool> UninstallAsync(string packageId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static NuGetPluginPackage Map(IPackageSearchMetadata metadata)
    {
        var version = metadata.Identity.Version;

        return new NuGetPluginPackage
        {
            PackageId = metadata.Identity.Id,
            Version = version.ToNormalizedString(),
            Title = metadata.Title,
            Description = metadata.Description,
            Authors = metadata.Authors,
            DownloadCount = metadata.DownloadCount,
            IconUrl = metadata.IconUrl?.ToString(),
            ProjectUrl = metadata.ProjectUrl?.ToString(),
            IsPrerelease = version.IsPrerelease,
            Published = metadata.Published,
        };
    }
}
