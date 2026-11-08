using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// How a trigger run ended.
/// </summary>
public enum TriggerRunOutcome
{
    /// <summary>The run is still in progress.</summary>
    Running,

    /// <summary>The agent answered and the run completed.</summary>
    Succeeded,

    /// <summary>The run threw an error; <see cref="TriggerRunRecord.Message"/> says what happened.</summary>
    Failed,

    /// <summary>The trigger was not valid and therefore not executed.</summary>
    Invalid,

    /// <summary>The user declined the run.</summary>
    Rejected,

    /// <summary>The confirmation timed out, so the run did not happen.</summary>
    TimedOut,

    /// <summary>A previous run was still active; this firing was dropped.</summary>
    Skipped,
}

/// <summary>
/// Why a trigger fired.
/// </summary>
public enum TriggerRunCause
{
    /// <summary>Fired by the scheduler (schedule, interval, file change, webhook).</summary>
    Automatic,

    /// <summary>Started by the user from the management page.</summary>
    Manual,

    /// <summary>Fired while the application shuts down.</summary>
    Shutdown,
}

/// <summary>
/// One entry of the trigger run log.
/// </summary>
public sealed class TriggerRunRecord
{
    /// <summary>Unique identifier of the entry.</summary>
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    /// <summary>Identifier of the trigger.</summary>
    public string TriggerId { get; init; } = string.Empty;

    /// <summary>Name of the trigger at the time of the run.</summary>
    public string TriggerName { get; init; } = string.Empty;

    /// <summary>When the run started (UTC).</summary>
    public DateTimeOffset StartedAt { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>When the run ended (UTC).</summary>
    public DateTimeOffset? FinishedAt { get; set; }

    /// <summary>Outcome of the run.</summary>
    public TriggerRunOutcome Outcome { get; set; } = TriggerRunOutcome.Running;

    /// <summary>Short summary: the answer excerpt, the error message or the reason for the skip.</summary>
    public string? Message { get; set; }

    /// <summary>How the run was started.</summary>
    public TriggerRunCause Cause { get; init; } = TriggerRunCause.Automatic;

    /// <summary>Gets the duration of a finished run.</summary>
    public TimeSpan? Duration => FinishedAt is { } finished ? finished - StartedAt : null;
}
