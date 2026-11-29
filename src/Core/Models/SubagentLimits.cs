namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Boundaries for the delegation settings an agent carries. The editor validates against these
/// values and <see cref="Services.SubagentService"/> clamps the timeout to the same range, so a
/// stored configuration can never mean something different at runtime.
/// </summary>
public static class SubagentLimits
{
    /// <summary>Highest delegation depth an agent may configure (0 disables delegation).</summary>
    public const int MaxDepth = 3;

    /// <summary>Lowest number of subagent runs allowed per answer.</summary>
    public const int MinBudget = 1;

    /// <summary>Highest number of subagent runs allowed per answer.</summary>
    public const int MaxBudget = 20;

    /// <summary>Lowest timeout a single subagent run may use.</summary>
    public const int MinTimeoutSeconds = 1;

    /// <summary>Highest timeout a single subagent run may use.</summary>
    public const int MaxTimeoutSeconds = 600;

    /// <summary>
    /// Tells whether an agent may delegate at all. The rule that only a granted target activates the
    /// feature is enforced by <see cref="Services.AgentFunctionSelector.IsPluginVisible"/>.
    /// </summary>
    /// <param name="agent">Agent to inspect; <see langword="null"/> means "no agent selected".</param>
    /// <returns><see langword="true"/> when at least one target agent is granted.</returns>
    public static bool AllowsDelegation(AgentConfig? agent)
        => agent is not null && agent.AllowedSubagentIds.Count > 0;
}