using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Plugin loader used when NuGet access is unavailable, for example in tests or headless
/// scenarios. It reports no plugins, refuses to load anything and never touches the disk.
/// </summary>
public sealed class NullNuGetPluginLoader : INuGetPluginLoader
{
    /// <inheritdoc />
    /// <remarks>Empty, because this loader never extracts a package.</remarks>
    public string PluginsDirectory => string.Empty;

    /// <inheritdoc />
    public IReadOnlyList<LoadedNuGetPlugin> LoadedPlugins => [];

    /// <inheritdoc />
    /// <remarks>Never raised, because nothing can change.</remarks>
    public event EventHandler? LoadedPluginsChanged
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<NuGetPluginPackage>> SearchAsync(
        string query,
        int skip = 0,
        int take = 20,
        bool includePrerelease = false,
        CancellationToken cancellationToken = default)
    {
        if (skip < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(skip), skip, "The number of skipped results must not be negative.");
        }

        if (take < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(take), take, "The number of requested results must not be negative.");
        }

        return Task.FromResult<IReadOnlyList<NuGetPluginPackage>>([]);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> GetVersionsAsync(
        string packageId,
        bool includePrerelease = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        return Task.FromResult<IReadOnlyList<string>>([]);
    }

    /// <inheritdoc />
    public Task<LoadedNuGetPlugin> LoadAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        throw new InvalidOperationException(
            "No NuGet plugin loader is available, so plugins cannot be loaded.");
    }

    /// <inheritdoc />
    /// <remarks>
    /// Reports <see cref="PluginPermission.None"/>, because no package can be inspected without a
    /// loader.
    /// </remarks>
    public Task<PluginPermission> GetRequiredPermissionsAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        return Task.FromResult(PluginPermission.None);
    }

    /// <inheritdoc />
    /// <remarks>
    /// Reports <see cref="PluginPermissionDeclaration.None"/>, because no package can be inspected
    /// without a loader.
    /// </remarks>
    public Task<PluginPermissionDeclaration> GetDeclarationAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);

        return Task.FromResult(PluginPermissionDeclaration.None);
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
}
