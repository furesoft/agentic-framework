using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A message the user composed while the model was still answering. The entry belongs to the
/// conversation it was typed in and disappears with it.
/// </summary>
public sealed class QueuedChatMessage
{
    /// <summary>Gets or sets the stable identifier used to remove or move the entry.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Gets or sets the text that is sent once the queue reaches the entry.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets the time the entry was queued.</summary>
    public DateTimeOffset QueuedAt { get; set; } = DateTimeOffset.UtcNow;
}
