using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// In-memory ring buffer of trigger runs. The newest entry comes first, and the oldest entries are
/// dropped once the capacity is reached.
/// </summary>
public sealed class TriggerRunLog : ITriggerRunLog
{
    /// <summary>Number of entries kept by default.</summary>
    public const int DefaultCapacity = 100;

    private readonly List<TriggerRunRecord> _entries = [];
    private readonly int _capacity;

    /// <summary>Initializes a new instance of the <see cref="TriggerRunLog"/> class.</summary>
    /// <param name="capacity">How many entries to keep; must be positive.</param>
    public TriggerRunLog(int capacity = DefaultCapacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), capacity, "The capacity must be positive.");
        }

        _capacity = capacity;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<TriggerRunRecord> Entries => _entries;

    /// <inheritdoc />
    public void Add(TriggerRunRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        _entries.Insert(0, record);

        while (_entries.Count > _capacity)
        {
            _entries.RemoveAt(_entries.Count - 1);
        }

        NotifyUpdated();
    }

    /// <inheritdoc />
    public void NotifyUpdated() => Changed?.Invoke(this, EventArgs.Empty);

    /// <inheritdoc />
    public TriggerRunRecord? Latest(string triggerId) =>
        string.IsNullOrEmpty(triggerId)
            ? null
            : _entries.FirstOrDefault(entry =>
                string.Equals(entry.TriggerId, triggerId, StringComparison.OrdinalIgnoreCase));

    /// <inheritdoc />
    public void Clear()
    {
        if (_entries.Count == 0)
        {
            return;
        }

        _entries.Clear();
        NotifyUpdated();
    }
}
