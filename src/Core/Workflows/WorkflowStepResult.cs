using System;

namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>
/// Outcome of one step, including the exact prompt that was sent so the user can see what the agent
/// was asked to do.
/// </summary>
/// <param name="Index">Zero-based position in the pipeline.</param>
/// <param name="AgentId">Identifier of the agent that ran the step.</param>
/// <param name="AgentName">Display name of that agent, or the identifier when it is gone.</param>
/// <param name="Prompt">The composed prompt that was sent.</param>
/// <param name="Status">State of the step.</param>
/// <param name="Duration">Wall-clock time of the step.</param>
/// <param name="Output">Answer of the agent, when the step succeeded.</param>
/// <param name="Error">Reason of a failure or cancellation.</param>
public sealed record WorkflowStepResult(
    int Index,
    string AgentId,
    string AgentName,
    string Prompt,
    WorkflowRunStatus Status,
    TimeSpan Duration,
    string? Output,
    string? Error);