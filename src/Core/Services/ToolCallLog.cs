using System;
using System.Collections.Generic;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// In-memory <see cref="IToolCallLog"/> that keeps the newest calls in a bounded list.
/// </summary>
/// <remarks>
/// Deliberately not persisted: the inspector is a developer tool for the current run, and writing
/// every payload to disk would both slow the answer down and store data the user never asked to
/// keep. The list is guarded by a lock because tool calls finish on thread pool threads while the
/// view reads the snapshot on the UI thread.
/// </remarks>
public sealed class ToolCallLog : IToolCallLog
{
    /// <summary>How many calls the log keeps before the oldest one is dropped.</summary>
    public const int DefaultMaxEntries = 500;

    private readonly Lock _sync = new();
    private readonly List<ToolCallLogEntry> _entries = [];

    /// <summary>Initializes a new instance of the <see cref="ToolCallLog"/> class.</summary>
    /// <param name="maxEntries">How many calls to keep; must be positive.</param>
    public ToolCallLog(int maxEntries = DefaultMaxEntries)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEntries);

        MaxEntries = maxEntries;
    }

    /// <inheritdoc />
    public event EventHandler? EntriesChanged;

    /// <inheritdoc />
    public int MaxEntries { get; }

    /// <inheritdoc />
    public Guid Start(string functionName, string? sessionId, string arguments)
    {
        var entry = new ToolCallLogEntry(
            Guid.NewGuid(),
            DateTimeOffset.Now,
            functionName ?? string.Empty,
            sessionId,
            arguments ?? string.Empty,
            null,
            ToolActivityState.Started,
            null);

        lock (_sync)
        {
            _entries.Add(entry);

            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveRange(0, _entries.Count - MaxEntries);
            }
        }

        EntriesChanged?.Invoke(this, EventArgs.Empty);
        return entry.Id;
    }

    /// <inheritdoc />
    public void Complete(Guid id, ToolActivityState state, string? result, TimeSpan duration)
    {
        var changed = false;

        lock (_sync)
        {
            for (var index = _entries.Count - 1; index >= 0; index--)
            {
                if (_entries[index].Id != id)
                {
                    continue;
                }

                _entries[index] = _entries[index] with
                {
                    State = state,
                    Result = result,
                    Duration = duration,
                };

                changed = true;
                break;
            }
        }

        if (changed)
        {
            EntriesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ToolCallLogEntry> Snapshot()
    {
        lock (_sync)
        {
            return _entries.ToArray();
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        lock (_sync)
        {
            _entries.Clear();
        }

        EntriesChanged?.Invoke(this, EventArgs.Empty);
    }
}
