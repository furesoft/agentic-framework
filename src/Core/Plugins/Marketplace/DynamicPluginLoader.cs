using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Composition;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Plugins.Security;
using AvaloniaAgentWorkspace.Core.Plugins.Ui;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using NuGet.Protocol;
using NuGet.Protocol.Core.Types;

namespace AvaloniaAgentWorkspace.Core.Plugins.Marketplace;

/// <summary>
/// Discovers agent-workspace plugins on a NuGet v3 feed and loads the packages the user installs.
/// Loading installs the package on disk, composes its MEF exports, registers the
/// <c>[KernelFunction]</c> methods of every agent contributor with the Semantic Kernel and hands
/// the navigation pages of every UI contributor to the <see cref="IPluginUiRegistry"/>.
/// Unloading reverses both: it deregisters the kernel functions, removes the navigation pages and
/// disposes the collectible load context, so no restart is needed. Uninstalling additionally
/// deletes the extracted files.
/// </summary>
public sealed class DynamicPluginLoader : INuGetPluginLoader
{
    /// <summary>The public NuGet v3 feed used for plugin discovery.</summary>
    public const string DefaultSourceUrl = "https://api.nuget.org/v3/index.json";

    /// <summary>Folder below the data directory that holds installed plugins.</summary>
    public const string PluginsFolderName = "plugins";

    // A search only returns what the ecosystem filter accepts, which can be a small share of the
    // feed answer. The loader therefore scans a bounded number of pages per term instead of
    // returning the first page and leaving the result list half empty.
    private const int MinimumSearchPageSize = 20;
    private const int MaxSearchPages = 4;

    private readonly IAppSettingsService _settingsService;
    private readonly IPluginPackageManager _packageManager;
    private readonly IPluginCompositionService _compositionService;
    private readonly IPluginPermissionService _permissionService;
    private readonly ISemanticKernelService _kernelService;
    private readonly IPluginUiRegistry _uiRegistry;
    private readonly ILogger<DynamicPluginLoader> _logger;
    private readonly SourceRepository _repository;
    private readonly Lock _sync = new();

    // Loaded plugins and their compositions live side by side: the state is what the UI shows,
    // the composition keeps the container and the collectible load context alive until unload.
    private readonly List<LoadedNuGetPlugin> _loaded = [];
    private readonly Dictionary<string, ComposedPlugin> _compositions =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates a loader that searches the public NuGet feed.</summary>
    /// <param name="settingsService">Provides the data directory used for installed plugins.</param>
    /// <param name="packageManager">Downloads and extracts the packages.</param>
    /// <param name="compositionService">Composes the package assemblies through MEF.</param>
    /// <param name="permissionService">Answers whether the user approved a package's capabilities.</param>
    /// <param name="kernelService">Receives the <c>[KernelFunction]</c> methods of the plugins.</param>
    /// <param name="uiRegistry">Receives the navigation pages of the UI plugins.</param>
    /// <param name="logger">Receives diagnostics for failed feed requests and skipped plugins.</param>
    public DynamicPluginLoader(
        IAppSettingsService settingsService,
        IPluginPackageManager packageManager,
        IPluginCompositionService compositionService,
        IPluginPermissionService permissionService,
        ISemanticKernelService kernelService,
        IPluginUiRegistry uiRegistry,
        ILogger<DynamicPluginLoader> logger)
    {
        ArgumentNullException.ThrowIfNull(settingsService);
        ArgumentNullException.ThrowIfNull(packageManager);
        ArgumentNullException.ThrowIfNull(compositionService);
        ArgumentNullException.ThrowIfNull(permissionService);
        ArgumentNullException.ThrowIfNull(kernelService);
        ArgumentNullException.ThrowIfNull(uiRegistry);
        ArgumentNullException.ThrowIfNull(logger);

        _settingsService = settingsService;
        _packageManager = packageManager;
        _compositionService = compositionService;
        _permissionService = permissionService;
        _kernelService = kernelService;
        _uiRegistry = uiRegistry;
        _logger = logger;
        _repository = Repository.Factory.GetCoreV3(DefaultSourceUrl);
    }

    /// <inheritdoc />
    public string PluginsDirectory =>
        Path.Combine(
            AppSettingsPaths.ResolveDataDirectory(_settingsService.Current),
            PluginsFolderName);

    /// <inheritdoc />
    public IReadOnlyList<LoadedNuGetPlugin> LoadedPlugins
    {
        get
        {
            lock (_sync)
            {
                return [.. _loaded];
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler? LoadedPluginsChanged;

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

            // Only ecosystem packages reach the marketplace: a plain feed search would surface
            // arbitrary NuGet content. A blank query searches the ecosystem markers themselves,
            // so the browsing list stays meaningful instead of listing the most downloaded
            // packages of the whole feed.
            var matches = new List<NuGetPluginPackage>(take);
            var seenPackageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var term in PluginPackageRelevance.ResolveSearchTerms(trimmed))
            {
                if (matches.Count >= take)
                {
                    break;
                }

                await CollectMatchesAsync(
                    searchResource,
                    term,
                    filter,
                    skip,
                    take,
                    matches,
                    seenPackageIds,
                    cancellationToken).ConfigureAwait(false);
            }

            _logger.LogInformation(
                "NuGet search for '{Query}' returned {MatchCount} ecosystem package(s).",
                trimmed,
                matches.Count);

            return matches;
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
    public async Task<LoadedNuGetPlugin> LoadAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        ThrowIfAlreadyLoaded(packageId);

        var package = await _packageManager
            .InstallAsync(packageId, version, cancellationToken)
            .ConfigureAwait(false);

        var composition = _compositionService.Compose(package);

        // The consent gate sits between composing and registering: nothing of an unapproved
        // package may reach the kernel or the UI, and the context has to be released right away
        // so the assemblies stay collectible.
        if (!_permissionService.IsGranted(package.PackageId, composition.Permissions))
        {
            var granted = _permissionService.GetGranted(package.PackageId);
            composition.Dispose();

            _logger.LogWarning(
                "Plugin package '{PackageId}' requires {Required} but only {Granted} is approved; not loading it.",
                package.PackageId,
                composition.Permissions,
                granted);

            throw new PluginPermissionDeniedException(package.PackageId, composition.Permissions, granted);
        }

        // The same gate for the capabilities the package declares for itself. Only ids that
        // already passed validation are asked for, so a malformed declaration cannot block a load.
        var requiredCustom = composition.CustomPermissions.Select(custom => custom.Id).ToArray();

        // Approvals of a previous version that the package no longer declares are dropped here:
        // a hand-edited settings file must never hand out a right the package cannot ask for.
        PruneCustomApprovals(package.PackageId, requiredCustom);

        if (!_permissionService.IsCustomGranted(package.PackageId, requiredCustom))
        {
            var approvedCustom = _permissionService.GetGrantedCustom(package.PackageId);
            var missingCustom = PluginCustomPermissions.Missing(approvedCustom, requiredCustom);
            composition.Dispose();

            _logger.LogWarning(
                "Plugin package '{PackageId}' requires the custom capabilities {Required} but only {Granted} is approved; not loading it.",
                package.PackageId,
                string.Join(", ", requiredCustom),
                string.Join(", ", approvedCustom));

            throw new PluginPermissionDeniedException(package.PackageId, missingCustom);
        }

        var assemblyPath = composition.AssemblyPaths.Count > 0 ? composition.AssemblyPaths[0] : string.Empty;

        var pluginNames = new List<string>();
        var functionNames = new List<string>();

        try
        {
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var agentPlugin in composition.AgentPlugins)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var functions = agentPlugin.AgentFunctions;
                if (functions is null)
                {
                    _logger.LogWarning(
                        "Plugin '{PluginId}' in package '{PackageId}' provides no agent functions; skipping it.",
                        agentPlugin.Id,
                        package.PackageId);

                    continue;
                }

                var pluginName = CreatePluginName(agentPlugin.Id, package.PackageId, usedNames);

                KernelPlugin kernelPlugin;
                try
                {
                    kernelPlugin = KernelPluginFactory.CreateFromObject(functions, pluginName);
                }
                catch (Exception exception) when (exception is KernelException or ArgumentException)
                {
                    // A plugin without any [KernelFunction] contributes nothing to the agent; it
                    // stays a UI-only contributor instead of failing the whole package.
                    _logger.LogWarning(
                        exception,
                        "Plugin '{PluginId}' in package '{PackageId}' exposes no [KernelFunction]; skipping it.",
                        agentPlugin.Id,
                        package.PackageId);

                    continue;
                }

                _kernelService.RegisterPlugin(functions, pluginName);
                pluginNames.Add(pluginName);
                functionNames.AddRange(kernelPlugin.Select(function => function.Name));

                if (assemblyPath.Length == 0)
                {
                    assemblyPath = functions.GetType().Assembly.Location;
                }
            }

            if (pluginNames.Count == 0)
            {
                throw new InvalidOperationException(
                    $"The package '{package.PackageId}' version '{package.Version}' contains no [KernelFunction] method to register.");
            }
        }
        catch
        {
            composition.Dispose();
            throw;
        }

        var state = new LoadedNuGetPlugin
        {
            PackageId = package.PackageId,
            Version = package.Version,
            PluginNames = pluginNames,
            InstallDirectory = package.InstallDirectory,
            AssemblyPath = assemblyPath,
            FunctionNames = functionNames,

            // Captured before the contributions are registered: unloading needs the ids to remove
            // their navigation pages again.
            UiPluginIds = [.. composition.UiPlugins.Select(uiPlugin => uiPlugin.Id)],
            Permissions = composition.Permissions,
        };

        lock (_sync)
        {
            // A concurrent load of the same package may have won the race while the package was
            // being installed; the second composition has to be dropped, not registered twice.
            if (!_compositions.TryAdd(package.PackageId, composition))
            {
                composition.Dispose();

                throw new InvalidOperationException(
                    $"The plugin package '{package.PackageId}' is already loaded.");
            }

            _loaded.Add(state);
        }

        // UI contributions become navigation pages. The registry raises its own event, so the
        // shell can add the entries without waiting for the next load.
        foreach (var uiPlugin in composition.UiPlugins)
        {
            _uiRegistry.Register(uiPlugin);
        }

        _logger.LogInformation(
            "Loaded plugin package '{PackageId}' version '{Version}' with {FunctionCount} kernel function(s): {FunctionNames}.",
            package.PackageId,
            package.Version,
            functionNames.Count,
            string.Join(", ", functionNames));

        LoadedPluginsChanged?.Invoke(this, EventArgs.Empty);

        return state;
    }

    /// <inheritdoc />
    public async Task<PluginPermission> GetRequiredPermissionsAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        var declaration = await GetDeclarationAsync(packageId, version, cancellationToken)
            .ConfigureAwait(false);

        return declaration.Capabilities;
    }

    /// <inheritdoc />
    public async Task<PluginPermissionDeclaration> GetDeclarationAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        // An already loaded package reports the declaration of its active composition; composing
        // it a second time would only cost another load context.
        lock (_sync)
        {
            if (_compositions.TryGetValue(packageId, out var existing))
            {
                return existing.Declaration;
            }
        }

        var package = await _packageManager
            .InstallAsync(packageId, version, cancellationToken)
            .ConfigureAwait(false);

        var composition = _compositionService.Compose(package);

        try
        {
            return composition.Declaration;
        }
        finally
        {
            composition.Dispose();
        }
    }

    /// <inheritdoc />
    public Task<bool> UnloadAsync(string packageId, CancellationToken cancellationToken = default)    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        cancellationToken.ThrowIfCancellationRequested();

        var loaded = TakeLoaded(packageId);

        if (loaded is null)
        {
            return Task.FromResult(false);
        }

        var (state, composition) = loaded.Value;

        foreach (var pluginName in state.PluginNames)
        {
            _kernelService.UnregisterPlugin(pluginName);
        }

        foreach (var uiPluginId in state.UiPluginIds)
        {
            _uiRegistry.Unregister(uiPluginId);
        }

        // Disposed outside the lock: tearing down the container and the load context must not
        // block a concurrent load.
        composition.Dispose();

        _logger.LogInformation(
            "Unloaded plugin package '{PackageId}' version '{Version}'; deregistered {PluginCount} kernel plugin(s): {PluginNames}.",
            state.PackageId,
            state.Version,
            state.PluginNames.Count,
            string.Join(", ", state.PluginNames));

        LoadedPluginsChanged?.Invoke(this, EventArgs.Empty);

        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public async Task<bool> UninstallAsync(string packageId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        // Unloading first keeps no collectible context alive while its files are deleted.
        await UnloadAsync(packageId, cancellationToken).ConfigureAwait(false);

        var installed = _packageManager
            .GetInstalledPackages()
            .Where(package => string.Equals(package.PackageId, packageId, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var removed = false;

        foreach (var package in installed)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await _packageManager
                    .UninstallAsync(package.PackageId, package.Version, cancellationToken)
                    .ConfigureAwait(false))
            {
                removed = true;
            }
        }

        if (removed)
        {
            _logger.LogInformation(
                "Uninstalled {VersionCount} version(s) of plugin package '{PackageId}' from disk.",
                installed.Length,
                packageId);
        }

        return removed;
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        ComposedPlugin[] compositions;

        lock (_sync)
        {
            compositions = [.. _compositions.Values];
            _compositions.Clear();
            _loaded.Clear();
        }

        foreach (var composition in compositions)
        {
            composition.Dispose();
        }

        // The pages reference view model types of unloaded assemblies, so they must go as well.
        _uiRegistry.Clear();

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Removes a loaded package from the bookkeeping and hands its state and composition to the
    /// caller, or returns <see langword="null"/> when the package is not loaded.
    /// </summary>
    private (LoadedNuGetPlugin State, ComposedPlugin Composition)? TakeLoaded(string packageId)
    {
        lock (_sync)
        {
            var index = _loaded.FindIndex(
                state => string.Equals(state.PackageId, packageId, StringComparison.OrdinalIgnoreCase));

            if (index < 0)
            {
                return null;
            }

            if (!_compositions.Remove(packageId, out var composition))
            {
                return null;
            }

            var state = _loaded[index];
            _loaded.RemoveAt(index);

            return (state, composition);
        }
    }

    private void ThrowIfAlreadyLoaded(string packageId)
    {
        lock (_sync)
        {
            if (_compositions.ContainsKey(packageId))
            {
                throw new InvalidOperationException(
                    $"The plugin package '{packageId}' is already loaded.");
            }
        }
    }

    /// <summary>
    /// Drops approved custom capabilities of a package that the package no longer declares.
    /// </summary>
    /// <remarks>
    /// An approval outlives a version change, but only for rights the new version still asks for.
    /// Without this, a package that removed a capability — or a settings file edited by hand —
    /// would keep a grant that nothing ever checked again.
    /// </remarks>
    /// <param name="packageId">Package id whose approval is pruned.</param>
    /// <param name="declaredIds">Custom ids the current version declares.</param>
    private void PruneCustomApprovals(string packageId, IReadOnlyList<string> declaredIds)
    {
        var approved = _permissionService.GetGrantedCustom(packageId);

        if (approved.Count == 0)
        {
            return;
        }

        var declared = new HashSet<string>(
            PluginCustomPermissions.NormalizeSet(declaredIds),
            StringComparer.Ordinal);

        var kept = approved
            .Where(id => declared.Contains(PluginCustomPermissions.Normalize(id)))
            .ToArray();

        if (kept.Length == approved.Count)
        {
            return;
        }

        _logger.LogInformation(
            "Dropping {Count} approved custom capability/capabilities of package '{PackageId}' that the installed version no longer declares.",
            approved.Count - kept.Length,
            packageId);

        _permissionService.SetGrantedCustom(packageId, kept);
    }

    /// <summary>
    /// Derives the kernel plugin name from the plugin id, falling back to the package id. Dots,
    /// dashes and any other separator become underscores because <c>[KernelFunction]</c> names may
    /// only contain letters, digits and underscores.
    /// </summary>
    private static string CreatePluginName(string pluginId, string packageId, HashSet<string> usedNames)
    {
        var baseName = ToName(pluginId);

        if (baseName.Length == 0)
        {
            baseName = ToName(packageId);
        }

        if (baseName.Length == 0)
        {
            baseName = "plugin";
        }

        var uniqueName = baseName;
        var suffix = 2;

        while (!usedNames.Add(uniqueName))
        {
            uniqueName = $"{baseName}_{suffix}";
            suffix++;
        }

        return uniqueName;
    }

    private static string ToName(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value)
        {
            builder.Append(char.IsAsciiLetterOrDigit(character) ? character : '_');
        }

        return builder.ToString().Trim('_');
    }

    /// <summary>
    /// Scans pages of one search term and appends the ecosystem packages it finds to
    /// <paramref name="matches"/>, stopping once the page budget is used up, the requested count is
    /// reached or the feed runs out of hits.
    /// </summary>
    private static async Task CollectMatchesAsync(
        PackageSearchResource searchResource,
        string term,
        SearchFilter filter,
        int skip,
        int take,
        List<NuGetPluginPackage> matches,
        HashSet<string> seenPackageIds,
        CancellationToken cancellationToken)
    {
        // The filter drops hits, so more has to be read than the caller asked for; otherwise a
        // query whose first page holds few ecosystem packages would show an almost empty list.
        var pageSize = Math.Max(take, MinimumSearchPageSize);

        for (var page = 0; page < MaxSearchPages && matches.Count < take; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var pageResults = await searchResource
                .SearchAsync(
                    term,
                    filter,
                    skip + (page * pageSize),
                    pageSize,
                    NuGet.Common.NullLogger.Instance,
                    cancellationToken)
                .ConfigureAwait(false);

            var pageHeldHits = false;

            foreach (var metadata in pageResults)
            {
                pageHeldHits = true;

                var package = Map(metadata);

                if (!PluginPackageRelevance.IsRelevant(package) || !seenPackageIds.Add(package.PackageId))
                {
                    continue;
                }

                matches.Add(package);

                if (matches.Count >= take)
                {
                    break;
                }
            }

            // A shorter-than-requested page is the feed's way of saying there is nothing more.
            if (!pageHeldHits)
            {
                return;
            }
        }
    }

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
            Tags = SplitTags(metadata.Tags),
            DownloadCount = metadata.DownloadCount,
            IconUrl = metadata.IconUrl?.ToString(),
            ProjectUrl = metadata.ProjectUrl?.ToString(),
            IsPrerelease = version.IsPrerelease,
            Published = metadata.Published,
        };
    }

    /// <summary>
    /// Splits the space separated tag string of a feed answer into single tags. Commas and
    /// semicolons are accepted as well, because feeds differ in how they join them.
    /// </summary>
    private static string[] SplitTags(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags))
        {
            return [];
        }

        return tags.Split(
            [' ', ',', ';'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
