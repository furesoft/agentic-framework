using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Collects every tool call with its raw payloads, so the developer inspector can show what the
/// model actually sent and what the tool actually returned.
/// </summary>
/// <remarks>
/// A call is opened when the model asks for it and closed when the tool answers, which is why the
/// interface hands out an id instead of storing a finished entry only: a hanging or cancelled call
/// must stay visible as "started" rather than disappear. Implementations keep a bounded history and
/// must never throw.
/// </remarks>
public interface IToolCallLog
{
    /// <summary>Raised after an entry was added, completed or cleared.</summary>
    event EventHandler? EntriesChanged;

    /// <summary>Gets how many calls the log keeps before the oldest one is dropped.</summary>
    int MaxEntries { get; }

    /// <summary>Registers the start of a call.</summary>
    /// <param name="functionName">Plugin-qualified function name.</param>
    /// <param name="sessionId">Chat session that caused the call, or <see langword="null"/>.</param>
    /// <param name="arguments">Raw JSON of the arguments, already limited.</param>
    /// <returns>The id to pass to <see cref="Complete"/>.</returns>
    Guid Start(string functionName, string? sessionId, string arguments);

    /// <summary>Records how a call ended.</summary>
    /// <param name="id">Id returned by <see cref="Start"/>; ignored when unknown.</param>
    /// <param name="state">Final state of the call.</param>
    /// <param name="result">Raw result text, or <see langword="null"/> when there is none.</param>
    /// <param name="duration">How long the call took.</param>
    void Complete(Guid id, ToolActivityState state, string? result, TimeSpan duration);

    /// <summary>Gets a copy of the collected calls, oldest first.</summary>
    /// <returns>The entries; never <see langword="null"/>.</returns>
    IReadOnlyList<ToolCallLogEntry> Snapshot();

    /// <summary>Drops every collected call.</summary>
    void Clear();
}
