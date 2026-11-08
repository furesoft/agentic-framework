using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Keeps the notifications and decisions of the recent past. The list is bounded: when it grows
/// past the limit the oldest entries drop out.
/// </summary>
public interface INotificationHistoryService
{
    /// <summary>Raised after an entry was added or changed.</summary>
    event EventHandler? Changed;

    /// <summary>Gets the recorded entries, newest first.</summary>
    IReadOnlyList<NotificationHistoryEntry> Entries { get; }

    /// <summary>Gets the number of entries the user has not read yet.</summary>
    int UnreadCount { get; }

    /// <summary>Adds an entry and returns it, so the caller can update it later.</summary>
    NotificationHistoryEntry Add(NotificationHistoryEntry entry);

    /// <summary>Stores the answer of a decision.</summary>
    /// <param name="entryId">Identifier of the entry created by <see cref="Add"/>.</param>
    /// <param name="answer">Chosen action, or <see langword="null"/> when nothing was chosen.</param>
    void SetAnswer(string entryId, string? answer);

    /// <summary>Marks a single entry as read.</summary>
    void MarkRead(string entryId);

    /// <summary>Marks every entry as read.</summary>
    void MarkAllRead();

    /// <summary>Removes every entry.</summary>
    void Clear();
}
