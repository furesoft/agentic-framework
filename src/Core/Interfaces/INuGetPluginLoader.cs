using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Searches nuget.org, downloads plugin packages and loads their assemblies into isolated,
/// collectible contexts so a plugin can be removed again without restarting the application.
/// </summary>
public interface INuGetPluginLoader : IAsyncDisposable
{
    /// <summary>
    /// Root directory that holds all extracted plugin packages, laid out as
    /// <c>{PluginsDirectory}/{packageId}/{version}</c>.
    /// </summary>
    string PluginsDirectory { get; }

    /// <summary>Plugins currently loaded into the kernel (empty while nothing is loaded).</summary>
    IReadOnlyList<LoadedNuGetPlugin> LoadedPlugins { get; }

    /// <summary>
    /// Raised after <see cref="LoadedPlugins"/> changed, either because a plugin was loaded,
    /// unloaded or uninstalled.
    /// </summary>
    event EventHandler? LoadedPluginsChanged;

    /// <summary>
    /// Searches the NuGet v3 API for plugin packages. Only packages that belong to the plugin
    /// ecosystem are returned, which means they are related to the Semantic Kernel or carry the
    /// <c>agentic-framework</c> tag.
    /// </summary>
    /// <param name="query">
    /// Search terms; an empty string searches the ecosystem markers themselves, so the marketplace
    /// can offer a meaningful starting list.
    /// </param>
    /// <param name="skip">Number of results to skip (paging).</param>
    /// <param name="take">Maximum number of results to return.</param>
    /// <param name="includePrerelease">Whether prerelease versions may be resolved.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The matching ecosystem packages, ordered by the feed's relevance ranking.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="skip"/> or <paramref name="take"/> is negative.
    /// </exception>
    Task<IReadOnlyList<NuGetPluginPackage>> SearchAsync(
        string query,
        int skip = 0,
        int take = 20,
        bool includePrerelease = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the published versions of a package, newest first.
    /// </summary>
    /// <param name="packageId">Package id to inspect.</param>
    /// <param name="includePrerelease">Whether prerelease versions are listed.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="ArgumentException"><paramref name="packageId"/> is empty.</exception>
    Task<IReadOnlyList<string>> GetVersionsAsync(
        string packageId,
        bool includePrerelease = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the package if needed, extracts it below <see cref="PluginsDirectory"/>, loads
    /// its assemblies into a collectible context, registers every <c>[KernelFunction]</c> with
    /// the kernel and returns the resulting plugin state.
    /// </summary>
    /// <param name="packageId">Package id to load.</param>
    /// <param name="version">Exact version to load.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="packageId"/> or <paramref name="version"/> is empty.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The package is already loaded, or it contains no <c>[KernelFunction]</c> method.
    /// </exception>
    /// <exception cref="Plugins.Security.PluginPermissionDeniedException">
    /// The package declares host capabilities the user has not approved. The composition has been
    /// disposed and nothing was registered with the kernel or the UI.
    /// </exception>
    Task<LoadedNuGetPlugin> LoadAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Determines the host capabilities a plugin package needs without activating it: the package
    /// is downloaded and composed, its declaration is read, and the composition is disposed again.
    /// This is what the user is shown before deciding whether to approve the package.
    /// </summary>
    /// <remarks>
    /// A package that is already loaded reports the declaration of its active composition, so no
    /// second load context is created. A package that declares nothing reports
    /// <see cref="PluginPermission.None"/>.
    /// </remarks>
    /// <param name="packageId">Package id to inspect.</param>
    /// <param name="version">Exact version to inspect.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The capabilities the package declares — the union of its contributors' declarations.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="packageId"/> or <paramref name="version"/> is empty.
    /// </exception>
    Task<PluginPermission> GetRequiredPermissionsAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the full capability declaration of a package — the fixed capabilities and the
    /// capabilities it declares for itself — so the consent UI can list every right separately.
    /// </summary>
    /// <remarks>
    /// A package that is already loaded reports the declaration of its active composition, so no
    /// second load context is created. Declarations that are not namespaced to the package are
    /// dropped and reported through <see cref="PluginPermissionDeclaration.InvalidCustomPermissionIds"/>.
    /// </remarks>
    /// <param name="packageId">Package id to inspect.</param>
    /// <param name="version">Exact version to inspect.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The declaration of the package, or <see cref="PluginPermissionDeclaration.None"/>.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="packageId"/> or <paramref name="version"/> is empty.
    /// </exception>
    Task<PluginPermissionDeclaration> GetDeclarationAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Unregisters the plugin's functions from the kernel and unloads its collectible context,
    /// so the assemblies can be collected. Files on disk are kept, which makes this the
    /// "disable" path.
    /// </summary>
    /// <param name="packageId">Package id to unload.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> when a loaded plugin was unloaded; <c>false</c> when it was not loaded.</returns>
    /// <exception cref="ArgumentException"><paramref name="packageId"/> is empty.</exception>
    Task<bool> UnloadAsync(string packageId, CancellationToken cancellationToken = default);    /// <summary>
    /// Unloads the plugin like <see cref="UnloadAsync"/> and then deletes its extracted files.
    /// Every installed version of the package is removed.
    /// </summary>
    /// <param name="packageId">Package id to uninstall.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><c>true</c> when files were removed; <c>false</c> when nothing was installed.</returns>
    /// <exception cref="ArgumentException"><paramref name="packageId"/> is empty.</exception>
    Task<bool> UninstallAsync(string packageId, CancellationToken cancellationToken = default);
}
