namespace AvaloniaAgentWorkspace.Core.Plugins.Contracts;

/// <summary>
/// How a plugin agent receives its data. The default is <see cref="OnDemand"/>: nothing is loaded
/// up front and the agent fetches what it needs through its own functions.
/// </summary>
public enum PluginAgentContextStrategy
{
    /// <summary>Content is fetched only through tool calls, never preloaded.</summary>
    OnDemand = 0,

    /// <summary>A small preloaded summary is provided instead of tool calls.</summary>
    Preloaded,

    /// <summary>A small preloaded summary plus on-demand tools.</summary>
    Both,

    /// <summary>The agent works without any plugin data.</summary>
    None,
}