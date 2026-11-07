using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Composition;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Loads installed plugin packages into an isolated collectible context and composes their MEF
/// exports.
/// </summary>
public interface IPluginCompositionService
{
    /// <summary>
    /// Loads every assembly of an installed package into a fresh collectible load context and
    /// composes the plugins it exports.
    /// </summary>
    /// <param name="package">The installed package to compose.</param>
    /// <returns>The composition that owns the loaded assemblies.</returns>
    /// <exception cref="System.ArgumentNullException"><paramref name="package"/> is <see langword="null"/>.</exception>
    /// <exception cref="System.IO.DirectoryNotFoundException">The install directory does not exist.</exception>
    /// <exception cref="System.InvalidOperationException">
    /// No assembly could be loaded, or the loaded assemblies export no plugin.
    /// </exception>
    ComposedPlugin Compose(InstalledPluginPackage package);
}
