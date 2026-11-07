using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Ui;

/// <summary>
/// Collects the navigation pages of the loaded UI plugins so the shell can render them.
/// </summary>
/// <remarks>
/// The registry decouples the plugin loader from the application shell: the loader registers the
/// contributions it composed, the shell subscribes to <see cref="PagesChanged"/> and rebuilds its
/// navigation. Implementations raise the event off the UI thread when a load runs in the
/// background, so subscribers marshal to their own thread.
/// </remarks>
public interface IPluginUiRegistry
{
    /// <summary>Pages of all registered plugins, ordered by <see cref="PluginPage.SortOrder"/>.</summary>
    IReadOnlyList<PluginPage> Pages { get; }

    /// <summary>Raised after the set of pages changed.</summary>
    event EventHandler? PagesChanged;

    /// <summary>
    /// Registers the pages of a UI plugin. Pages a previous registration of the same plugin
    /// contributed are replaced, so loading a newer version does not duplicate entries.
    /// </summary>
    /// <param name="plugin">Plugin whose contributions are registered.</param>
    /// <returns>The pages that were added.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="plugin"/> is <see langword="null"/>.</exception>
    IReadOnlyList<PluginPage> Register(IUiPlugin plugin);

    /// <summary>Removes every page a plugin contributed.</summary>
    /// <param name="pluginId">Id of the plugin to remove.</param>
    /// <returns>The pages that were removed.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="pluginId"/> is <see langword="null"/>, empty or whitespace.
    /// </exception>
    IReadOnlyList<PluginPage> Unregister(string pluginId);

    /// <summary>Removes all pages; used when the loader shuts down.</summary>
    void Clear();
}
