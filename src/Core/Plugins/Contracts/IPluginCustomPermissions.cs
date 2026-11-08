using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// Optional plugin contract through which a plugin package declares its own capabilities in
/// addition to the fixed host capabilities of <see cref="IPluginPermissions"/>.
/// </summary>
/// <remarks>
/// A contributor that does not implement this contract simply declares nothing. Every declared id
/// has to start with the plugin's own id (<c>{pluginId}/{name}</c>); declarations that do not are
/// ignored and reported as invalid instead of being granted.
/// </remarks>
public interface IPluginCustomPermissions
{
    /// <summary>Gets the custom capabilities the contributor declares.</summary>
    IReadOnlyList<PluginCustomPermission> CustomPermissions { get; }
}
