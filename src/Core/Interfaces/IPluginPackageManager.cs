using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Downloads plugin packages from a NuGet feed and keeps them on disk, one directory per package
/// and version, so several versions can coexist and a rollback needs no download.
/// </summary>
public interface IPluginPackageManager
{
    /// <summary>
    /// Root directory that holds all extracted plugin packages, laid out as
    /// <c>{PluginsDirectory}/{packageId}/{version}</c>.
    /// </summary>
    string PluginsDirectory { get; }

    /// <summary>
    /// Builds the directory a package version is installed to without touching the file system.
    /// Package id and version are lower-cased so case variations of the same package collide
    /// instead of occupying two directories.
    /// </summary>
    /// <param name="packageId">Package id, for example <c>SemanticKernel.Plugins.MsGraph</c>.</param>
    /// <param name="version">Exact package version.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="packageId"/> or <paramref name="version"/> is empty or not usable as a
    /// directory name.
    /// </exception>
    string GetInstallDirectory(string packageId, string version);

    /// <summary>
    /// Determines whether a package version is extracted on disk and contains at least one
    /// assembly.
    /// </summary>
    /// <param name="packageId">Package id to check.</param>
    /// <param name="version">Exact package version.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="packageId"/> or <paramref name="version"/> is empty or not usable as a
    /// directory name.
    /// </exception>
    bool IsInstalled(string packageId, string version);

    /// <summary>Lists every package version currently present on disk.</summary>
    IReadOnlyList<InstalledPluginPackage> GetInstalledPackages();

    /// <summary>
    /// Downloads a package and extracts it below <see cref="PluginsDirectory"/>. An already
    /// installed version is returned without touching the feed.
    /// </summary>
    /// <param name="packageId">Package id to install.</param>
    /// <param name="version">Exact package version to install.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <exception cref="ArgumentException">
    /// <paramref name="packageId"/> or <paramref name="version"/> is empty, or
    /// <paramref name="version"/> is not a valid NuGet version.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The feed could not be queried or does not provide the requested package version.
    /// </exception>
    Task<InstalledPluginPackage> InstallAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default);

    /// <summary>Removes an installed package version from disk.</summary>
    /// <param name="packageId">Package id to remove.</param>
    /// <param name="version">Exact package version to remove.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see langword="true"/> when files were deleted, otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="packageId"/> or <paramref name="version"/> is empty or not usable as a
    /// directory name.
    /// </exception>
    Task<bool> UninstallAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default);
}
