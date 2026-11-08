using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Shows the decisions that are still open when the application starts. The asking caller is gone
/// after a restart, so the answer is only written back into the history; the notification centre
/// offers the same entries afterwards.
/// </summary>
public sealed class OpenDecisionService : IOpenDecisionService
{
    /// <summary>Wait per re-offered decision; unanswered ones simply stay open.</summary>
    public static readonly TimeSpan ReofferTimeout = TimeSpan.FromMinutes(2);

    private readonly INotificationHistoryService _history;
    private readonly IHostNotificationService _notifications;
    private readonly ILogger<OpenDecisionService>? _logger;

    /// <summary>Initializes a new instance of the <see cref="OpenDecisionService"/> class.</summary>
    /// <param name="history">Source of the open decisions.</param>
    /// <param name="notifications">Host that shows the decision again.</param>
    /// <param name="logger">Optional logger.</param>
    public OpenDecisionService(
        INotificationHistoryService history,
        IHostNotificationService notifications,
        ILogger<OpenDecisionService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(notifications);

        _history = history;
        _notifications = notifications;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task ReofferAsync(CancellationToken cancellationToken = default)
    {
        // Newest first: the most recent question is the one the user is most likely to expect.
        var open = _history.Entries
            .Where(static entry => entry.IsOpenDecision)
            .OrderByDescending(static entry => entry.CreatedAt)
            .ToArray();

        foreach (var entry in open)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var actions = BuildActions(entry);

            if (actions.Count == 0)
            {
                continue;
            }

            var request = new NotificationRequest
            {
                Title = entry.Title,
                Message = entry.Message,
                Severity = entry.Severity,
                Source = entry.Source,
                Actions = actions,
                RequiresDecision = true,
                Timeout = ReofferTimeout,
            };

            NotificationResult result;

            try
            {
                result = await _notifications.NotifyAsync(request, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "An open decision could not be offered again.");
                continue;
            }

            var matched = result.Match(request);

            if (matched.ActionId is { Length: > 0 } answer)
            {
                _history.SetAnswer(entry.Id, answer);
            }
        }
    }

    /// <summary>
    /// Rebuilds the buttons of a stored decision. Entries written by an older version only carry
    /// identifiers, which then act as their own label.
    /// </summary>
    private static List<NotificationAction> BuildActions(NotificationHistoryEntry entry)
    {
        var actions = new List<NotificationAction>(entry.Options.Count);

        for (var index = 0; index < entry.Options.Count; index++)
        {
            var id = entry.Options[index];

            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            var text = index < entry.OptionLabels.Count && !string.IsNullOrWhiteSpace(entry.OptionLabels[index])
                ? entry.OptionLabels[index]
                : id;

            actions.Add(new NotificationAction(id, text));
        }

        return actions;
    }
}
