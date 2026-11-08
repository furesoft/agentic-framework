using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One recorded notification or decision. The history is the data source of the notification
/// centre and of every later question about what the agent asked without an open chat.
/// </summary>
public sealed class NotificationHistoryEntry
{
    /// <summary>Stable identifier of the entry.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Creation time (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>Time the decision was answered (UTC); <see langword="null"/> while it is open.</summary>
    public DateTimeOffset? AnsweredAt { get; set; }

    /// <summary>Short heading.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Body text.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Urgency.</summary>
    public NotificationSeverity Severity { get; set; } = NotificationSeverity.Info;

    /// <summary>Source of the notification, for example <c>Trigger</c> or <c>Plugin</c>.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Action identifiers the user could pick, in display order.</summary>
    public List<string> Options { get; set; } = [];

    /// <summary>
    /// Localized button texts belonging to <see cref="Options"/>, same order. Older files only hold
    /// the identifiers; the notification centre then falls back to those.
    /// </summary>
    public List<string> OptionLabels { get; set; } = [];

    /// <summary>Chosen action identifier; <see langword="null"/> while unanswered.</summary>
    public string? Answer { get; set; }

    /// <summary>Whether the user read the entry.</summary>
    public bool IsRead { get; set; }

    /// <summary>
    /// Gets a value indicating whether the entry is a decision that is still waiting for an answer.
    /// Such an entry survives a restart and is offered again on the next start.
    /// </summary>
    public bool IsOpenDecision => Options.Count > 0 && Answer is null;

    /// <inheritdoc />
    public override string ToString() => $"{CreatedAt:u} {Title}: {Answer ?? "<open>"}";
}
