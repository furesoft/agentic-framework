using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Operations on the message queue of a conversation. The queue is a plain list on the session, so
/// the rules live here instead of in the page and can be tested without the UI.
/// </summary>
public static class ChatMessageQueue
{
    /// <summary>Queues a message and returns the stored entry.</summary>
    /// <param name="items">The queue of a conversation.</param>
    /// <param name="text">The text to queue; blank text is ignored.</param>
    /// <returns>The queued entry, or <see langword="null"/> when the text was blank.</returns>
    public static QueuedChatMessage? Enqueue(IList<QueuedChatMessage> items, string text)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var entry = new QueuedChatMessage
        {
            Text = text.Trim(),
            QueuedAt = DateTimeOffset.UtcNow,
        };

        items.Add(entry);
        return entry;
    }

    /// <summary>Takes the next message off the queue.</summary>
    /// <param name="items">The queue of a conversation.</param>
    /// <returns>The first entry, or <see langword="null"/> when the queue is empty.</returns>
    public static QueuedChatMessage? Dequeue(IList<QueuedChatMessage> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (items.Count == 0)
        {
            return null;
        }

        var entry = items[0];
        items.RemoveAt(0);
        return entry;
    }

    /// <summary>Removes a single entry.</summary>
    /// <param name="items">The queue of a conversation.</param>
    /// <param name="id">Identifier of the entry to drop.</param>
    /// <returns><see langword="true"/> when an entry was removed.</returns>
    public static bool Remove(IList<QueuedChatMessage> items, string id)
    {
        ArgumentNullException.ThrowIfNull(items);

        var index = IndexOf(items, id);

        if (index < 0)
        {
            return false;
        }

        items.RemoveAt(index);
        return true;
    }

    /// <summary>
    /// Moves an entry one position towards the front (<paramref name="offset"/> negative) or towards
    /// the end (positive). The first and last entry stay where they are.
    /// </summary>
    /// <param name="items">The queue of a conversation.</param>
    /// <param name="id">Identifier of the entry to move.</param>
    /// <param name="offset">-1 to move up, +1 to move down.</param>
    /// <returns><see langword="true"/> when the entry changed its position.</returns>
    public static bool Move(IList<QueuedChatMessage> items, string id, int offset)
    {
        ArgumentNullException.ThrowIfNull(items);

        var index = IndexOf(items, id);

        if (index < 0)
        {
            return false;
        }

        var target = index + Math.Sign(offset);

        if (target < 0 || target >= items.Count || target == index)
        {
            return false;
        }

        (items[index], items[target]) = (items[target], items[index]);
        return true;
    }

    /// <summary>Finds the position of an entry.</summary>
    /// <param name="items">The queue of a conversation.</param>
    /// <param name="id">Identifier of the entry to look for.</param>
    /// <returns>The zero based index, or <c>-1</c> when the entry is gone.</returns>
    public static int IndexOf(IList<QueuedChatMessage> items, string id)
    {
        ArgumentNullException.ThrowIfNull(items);

        for (var index = 0; index < items.Count; index++)
        {
            if (string.Equals(items[index].Id, id, StringComparison.Ordinal))
            {
                return index;
            }
        }

        return -1;
    }
}
