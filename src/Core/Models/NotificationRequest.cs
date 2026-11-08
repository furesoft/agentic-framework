using System;
using System.Collections.Generic;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// One button of a decision notification. The identifier is what the caller receives back, the
/// text is already localized by the caller so the host can display it without knowing the catalog.
/// </summary>
public sealed class NotificationAction
{
    /// <summary>Creates a missing action; the host refuses requests with such an entry.</summary>
    public NotificationAction()
    {
    }

    /// <summary>Creates an action.</summary>
    /// <param name="id">Identifier returned to the caller when the button is chosen.</param>
    /// <param name="text">Localized button text.</param>
    public NotificationAction(string id, string text)
    {
        Id = id;
        Text = text;
    }

    /// <summary>Identifier returned to the caller when the button is chosen.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Localized button text.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets a value indicating whether the entry can be shown.</summary>
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(Id) && !string.IsNullOrWhiteSpace(Text);

    /// <inheritdoc />
    public override string ToString() => $"{Id}: {Text}";
}

/// <summary>
/// Describes a notification the host should display. A plain message needs no actions; a decision
/// carries at least one action and is expected to stay visible until the user picked one (or the
/// timeout elapsed).
/// </summary>
public sealed class NotificationRequest
{
    /// <summary>Short heading of the notification.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Body text of the notification.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Urgency of the notification.</summary>
    public NotificationSeverity Severity { get; set; } = NotificationSeverity.Info;

    /// <summary>Buttons offered to the user, in display order.</summary>
    public IReadOnlyList<NotificationAction> Actions { get; set; } = [];

    /// <summary>
    /// How long the notification stays visible. <see langword="null"/> means the host default; a
    /// decision is kept open until the timeout elapsed.
    /// </summary>
    public TimeSpan? Timeout { get; set; }

    /// <summary>Whether the user has to pick an action before the notification may disappear.</summary>
    public bool RequiresDecision { get; set; }

    /// <summary>
    /// Identifier of the source, for example <c>Trigger</c> or <c>Plugin</c>. Only used for logging
    /// and the notification history.
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Checks the request before it reaches a host. A request without text would be an empty toast,
    /// and a decision without actions could never be answered.
    /// </summary>
    /// <returns>One validation code per problem; empty when the request can be displayed.</returns>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();

        if (string.IsNullOrWhiteSpace(Title))
        {
            problems.Add("TitleMissing");
        }

        if (string.IsNullOrWhiteSpace(Message))
        {
            problems.Add("MessageMissing");
        }

        if (!Enum.IsDefined(Severity))
        {
            problems.Add("SeverityUnknown");
        }

        if (Timeout is { } timeout && (timeout <= TimeSpan.Zero || timeout > TimeSpan.FromHours(1)))
        {
            problems.Add("TimeoutOutOfRange");
        }

        if (Actions.Any(action => action is null))
        {
            problems.Add("ActionMissing");
        }
        else
        {
            if (Actions.Any(action => !action.IsValid))
            {
                problems.Add("ActionInvalid");
            }

            var duplicate = Actions
                .GroupBy(action => action.Id, StringComparer.Ordinal)
                .Any(group => group.Count() > 1);

            if (duplicate)
            {
                problems.Add("ActionIdDuplicate");
            }
        }

        if (RequiresDecision && Actions.Count == 0)
        {
            problems.Add("DecisionWithoutActions");
        }

        return problems;
    }

    /// <summary>Gets a value indicating whether <see cref="Validate"/> reports no problem.</summary>
    public bool IsValid => Validate().Count == 0;
}
