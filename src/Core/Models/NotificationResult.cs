using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Outcome of a notification. A plain message always ends as <see cref="None"/>; a decision carries
/// the identifier of the chosen action, or <see cref="None"/> when the notification timed out or
/// was dismissed without a pick.
/// </summary>
public sealed class NotificationResult
{
    /// <summary>Result of a notification nobody answered.</summary>
    public static NotificationResult None { get; } = new();

    /// <summary>Creates a result.</summary>
    /// <param name="actionId">Chosen action, or <see langword="null"/> when nothing was chosen.</param>
    public NotificationResult(string? actionId = null) => ActionId = actionId;

    /// <summary>
    /// Identifier of the chosen action; <see langword="null"/> when the user dismissed the
    /// notification or the timeout elapsed.
    /// </summary>
    public string? ActionId { get; }

    /// <summary>Gets a value indicating whether the user picked an action.</summary>
    public bool HasDecision => !string.IsNullOrEmpty(ActionId);

    /// <summary>
    /// Maps the result onto one of the identifiers the request offered. Anything unknown - an id a
    /// stale host returned, a dismissal, a timeout - yields <see cref="None"/>.
    /// </summary>
    /// <param name="request">The request the result belongs to.</param>
    /// <returns>A result that is guaranteed to carry an identifier from the request.</returns>
    public NotificationResult Match(NotificationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!HasDecision)
        {
            return None;
        }

        foreach (var action in request.Actions)
        {
            if (string.Equals(action.Id, ActionId, StringComparison.Ordinal))
            {
                return this;
            }
        }

        return None;
    }

    /// <inheritdoc />
    public override string ToString() => ActionId ?? "<none>";
}
