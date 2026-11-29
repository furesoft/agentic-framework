using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Persistable configuration of an agent. The plain object carries no change notification;
/// the UI projects it into an observable view model.
/// </summary>
public sealed class AgentConfig
{
    /// <summary>Stable identifier, generated once and kept when the agent is edited.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Display name of the agent.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional short description shown in lists.</summary>
    public string? Description { get; set; }

    /// <summary>System prompt that is sent as the first message of every conversation.</summary>
    public string SystemPrompt { get; set; } = string.Empty;

    /// <summary>Model identifier passed to the provider, e.g. <c>qwen2.5-7b-instruct</c>.</summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>Sampling temperature; higher values produce more varied answers.</summary>
    public double Temperature { get; set; } = 0.7;

    /// <summary>Optional upper bound for the number of generated tokens.</summary>
    public int? MaxTokens { get; set; }

    /// <summary>
    /// How hard a reasoning model may think before it answers. The value travels to the provider
    /// through <c>reasoning_effort</c> - see <see cref="ReasoningEffortPolicy"/>; a session may
    /// override it without touching the agent.
    /// </summary>
    public ReasoningEffortLevel ReasoningEffort { get; set; } = ReasoningEffortLevel.Default;

    /// <summary>Names of the plugins exposed to this agent.</summary>
    public List<string> EnabledPlugins { get; set; } = [];

    /// <summary>Identifiers of agents this agent may delegate work to.</summary>
    public List<string> AllowedSubagentIds { get; set; } = [];

    /// <summary>Maximum subagent recursion depth.</summary>
    public int MaxSubagentDepth { get; set; } = 2;

    /// <summary>Maximum subagent runs for one answer.</summary>
    public int MaxSubagentsPerAnswer { get; set; } = 5;

    /// <summary>Timeout for a single subagent run, in seconds.</summary>
    public int SubagentTimeoutSeconds { get; set; } = 120;

    /// <summary>Creation timestamp (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Timestamp of the last edit (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
