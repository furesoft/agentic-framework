namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Describes the container format an agent card was read from or written to.
/// </summary>
public enum AgentCardFormat
{
    /// <summary>A single JSON document holding one or more agent configurations.</summary>
    Json = 0,

    /// <summary>A ZIP package holding the agent document plus a manifest.</summary>
    Package = 1,
}
