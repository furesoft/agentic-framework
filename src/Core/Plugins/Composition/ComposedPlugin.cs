using System;
using System.Collections.Generic;
using System.ComponentModel.Composition.Hosting;
using System.Linq;
using System.Runtime.Loader;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Composition;

/// <summary>
/// A plugin whose assemblies are loaded into their own collectible context and whose MEF exports
/// have been composed.
/// </summary>
/// <remarks>
/// Disposing the composition releases the MEF container and unloads the collectible load context,
/// which is the precondition for dropping the plugin from the running application without a
/// restart. De-registering the plugin's kernel functions is the caller's job, not this type's.
/// </remarks>
public sealed class ComposedPlugin : IDisposable
{
    private readonly CompositionContainer _container;
    private readonly PluginLoadContext _loadContext;

    internal ComposedPlugin(
        string packageId,
        string version,
        string installDirectory,
        IReadOnlyList<string> assemblyPaths,
        IReadOnlyList<IAgentWorkspacePlugin> plugins,
        CompositionContainer container,
        PluginLoadContext loadContext)
    {
        PackageId = packageId;
        Version = version;
        InstallDirectory = installDirectory;
        AssemblyPaths = assemblyPaths;
        Plugins = plugins;
        _container = container;
        _loadContext = loadContext;

        AgentPlugins = [.. plugins.OfType<IAgentPlugin>()];
        UiPlugins = [.. plugins.OfType<IUiPlugin>()];
        Permissions = AggregatePermissions(plugins);
    }

    /// <summary>Gets the NuGet package id the plugin was installed from.</summary>
    public string PackageId { get; }

    /// <summary>Gets the package version the plugin was installed from.</summary>
    public string Version { get; }

    /// <summary>Gets the directory the package content was extracted to.</summary>
    public string InstallDirectory { get; }

    /// <summary>Gets the assembly files that were loaded for this plugin.</summary>
    public IReadOnlyList<string> AssemblyPaths { get; }

    /// <summary>Gets every composed plugin contributor, regardless of the contracts it implements.</summary>
    public IReadOnlyList<IAgentWorkspacePlugin> Plugins { get; }

    /// <summary>Gets the contributors that provide agent capabilities.</summary>
    public IReadOnlyList<IAgentPlugin> AgentPlugins { get; }

    /// <summary>Gets the contributors that provide UI contributions.</summary>
    public IReadOnlyList<IUiPlugin> UiPlugins { get; }

    /// <summary>
    /// Gets the host capabilities the contributors of this package declare, which is the union of
    /// every <see cref="IPluginPermissions"/> they implement.
    /// </summary>
    /// <remarks>
    /// A contributor that does not implement <see cref="IPluginPermissions"/> declares nothing. A
    /// declaration that throws while being read is treated as <see cref="PluginPermission.All"/>:
    /// a broken plugin must not slip through the consent screen with fewer rights than it needs.
    /// </remarks>
    public PluginPermission Permissions { get; }

    /// <summary>Gets the collectible load context that owns the plugin's assemblies.</summary>
    public AssemblyLoadContext LoadContext => _loadContext;

    /// <summary>Gets a value indicating whether the composition has been released.</summary>
    public bool IsUnloaded { get; private set; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (IsUnloaded)
        {
            return;
        }

        _container.Dispose();
        _loadContext.Unload();
        IsUnloaded = true;
    }

    /// <summary>Unions the declarations of all contributors, failing safe towards more rights.</summary>
    private static PluginPermission AggregatePermissions(IReadOnlyList<IAgentWorkspacePlugin> plugins)
    {
        var permissions = PluginPermission.None;

        foreach (var contributor in plugins.OfType<IPluginPermissions>())
        {
            try
            {
                permissions |= contributor.Permissions;
            }
            catch (Exception)
            {
                return PluginPermission.All;
            }
        }

        return permissions;
    }
}
