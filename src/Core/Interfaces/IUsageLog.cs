using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Remembers the token usage of every request, so a later question ("what did this month cost?")
/// can be answered from stored numbers instead of from a recalculation.
/// </summary>
/// <remarks>
/// The log is a bounded history, not an accounting ledger: it keeps the newest entries and drops
/// the oldest once it is full, because the file has to stay small enough to load in a fraction of a
/// second. Implementations must never throw for a value they cannot store - a missing log entry is
/// a lost report line, while an exception would fail the answer the user is waiting for.
/// </remarks>
public interface IUsageLog
{
    /// <summary>Raised after an entry was added or the log was cleared.</summary>
    event EventHandler? Changed;

    /// <summary>Gets how many entries the log keeps before the oldest one is dropped.</summary>
    int MaxEntries { get; }

    /// <summary>Stores one request.</summary>
    /// <param name="entry">The reported usage of a single request.</param>
    void Record(UsageLogEntry entry);

    /// <summary>Gets a copy of the stored entries, oldest first.</summary>
    /// <returns>The entries; never <see langword="null"/>.</returns>
    IReadOnlyList<UsageLogEntry> Snapshot();

    /// <summary>Drops every stored entry.</summary>
    void Clear();
}
