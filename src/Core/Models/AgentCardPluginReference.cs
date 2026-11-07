namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Describes a plugin an agent card depends on. Plugins are compiled into the application, so a
/// card can only reference them by name instead of shipping their implementation.
/// </summary>
public sealed class AgentCardPluginReference
{
    /// <summary>Gets or sets the plugin name as used by <see cref="AgentConfig.EnabledPlugins"/>.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the plugin ships with this application.
    /// References that are not built in have to be resolved on the importing machine.
    /// </summary>
    public bool IsBuiltIn { get; set; }
}
