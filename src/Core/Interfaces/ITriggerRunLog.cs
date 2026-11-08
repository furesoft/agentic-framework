using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Bounded, in-memory log of trigger runs. Kept in memory on purpose: the log answers
/// "did it run and what came out" during a session and must not grow the settings file.
/// </summary>
public interface ITriggerRunLog
{
    /// <summary>Raised after an entry was added or updated.</summary>
    event EventHandler? Changed;

    /// <summary>Gets the entries, newest first.</summary>
    IReadOnlyList<TriggerRunRecord> Entries { get; }

    /// <summary>Adds an entry and trims the log to its capacity.</summary>
    /// <param name="record">The entry to add.</param>
    void Add(TriggerRunRecord record);

    /// <summary>Notifies subscribers that an existing entry changed.</summary>
    void NotifyUpdated();

    /// <summary>Gets the newest entry of a trigger.</summary>
    /// <param name="triggerId">Identifier of the trigger.</param>
    /// <returns>The newest entry, or <see langword="null"/> when the trigger never ran.</returns>
    TriggerRunRecord? Latest(string triggerId);

    /// <summary>Removes every entry.</summary>
    void Clear();
}

/// <summary>
/// Executes one trigger: resolves the agent, keeps a chat session per trigger and reports the
/// result. Works without an open main window.
/// </summary>
public interface ITriggerRunner
{
    /// <summary>Raised after a run finished, successfully or not.</summary>
    event EventHandler<TriggerRunRecord>? RunCompleted;

    /// <summary>Checks whether a trigger is currently running.</summary>
    /// <param name="triggerId">Identifier of the trigger.</param>
    bool IsRunning(string triggerId);

    /// <summary>Runs a trigger now.</summary>
    /// <param name="trigger">The trigger to run.</param>
    /// <param name="cause">Why the run happens.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The log entry of the run.</returns>
    Task<TriggerRunRecord> RunAsync(
        AgentTrigger trigger,
        TriggerRunCause cause,
        CancellationToken cancellationToken = default);
}
