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
/// Puts every question on a single queue, writes it into the history and maps the answer back.
/// Both the <c>Notify</c> kernel plugin and the trigger confirmation use this service, so there is
/// exactly one place that knows how a question becomes an answer.
/// </summary>
public sealed class UserDecisionService : IUserDecisionService
{
    /// <summary>Default wait for an answer (five minutes).</summary>
    public static readonly TimeSpan DefaultDecisionTimeout = TimeSpan.FromMinutes(5);

    private readonly IHostNotificationService _notifications;
    private readonly INotificationHistoryService _history;
    private readonly ILocalizationService _localization;
    private readonly ILogger<UserDecisionService>? _logger;
    private readonly TimeSpan _defaultTimeout;

    // Only one decision is shown at a time: a second question waits until the first is answered.
    private readonly SemaphoreSlim _queue = new(1, 1);

    /// <summary>Initializes a new instance of the <see cref="UserDecisionService"/> class.</summary>
    /// <param name="notifications">Host that displays the notification.</param>
    /// <param name="history">History the decision is recorded in.</param>
    /// <param name="localization">Source of the localized default texts.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="defaultTimeout">Wait for an answer when the caller does not set one.</param>
    public UserDecisionService(
        IHostNotificationService notifications,
        INotificationHistoryService history,
        ILocalizationService localization,
        ILogger<UserDecisionService>? logger = null,
        TimeSpan? defaultTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(localization);

        _notifications = notifications;
        _history = history;
        _localization = localization;
        _logger = logger;
        _defaultTimeout = defaultTimeout is { } timeout && timeout > TimeSpan.Zero
            ? timeout
            : DefaultDecisionTimeout;
    }

    /// <inheritdoc />
    public async Task<string?> AskAsync(
        string question,
        IReadOnlyList<string> options,
        TimeSpan? timeout = null,
        string source = "",
        CancellationToken cancellationToken = default)
    {
        if (options is null || options.Count == 0)
        {
            _logger?.LogWarning("A question without options was dropped.");
            return null;
        }

        var actions = new List<NotificationAction>(options.Count);

        foreach (var option in options)
        {
            if (string.IsNullOrWhiteSpace(option))
            {
                continue;
            }

            actions.Add(new NotificationAction(option, option));
        }

        if (actions.Count == 0)
        {
            _logger?.LogWarning("A question without usable options was dropped.");
            return null;
        }

        var request = new NotificationRequest
        {
            Title = _localization["Notify.DecisionTitle"],
            Message = question,
            Severity = NotificationSeverity.Info,
            Actions = actions,
            RequiresDecision = true,
            Timeout = timeout,
            Source = source,
        };

        var result = await AskAsync(request, cancellationToken).ConfigureAwait(false);

        return result.ActionId;
    }

    /// <inheritdoc />
    public async Task<NotificationResult> AskAsync(
        NotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var problems = request.Validate();

        if (problems.Count > 0)
        {
            _logger?.LogWarning(
                "A decision was dropped because the request is invalid ({Problems}).",
                string.Join(", ", problems));

            return NotificationResult.None;
        }

        await _queue.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            // The host needs a deadline it can count down; the request may not carry one.
            request.Timeout ??= _defaultTimeout;
            request.RequiresDecision = true;

            var entry = _history.Add(new NotificationHistoryEntry
            {
                Title = request.Title,
                Message = request.Message,
                Severity = request.Severity,
                Source = request.Source,
                Options = [.. request.Actions.Select(static action => action.Id)],
                OptionLabels = [.. request.Actions.Select(static action => action.Text)],
            });

            NotificationResult result;

            try
            {
                result = await _notifications.NotifyAsync(request, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                result = NotificationResult.None;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "The notification host failed; the question stays unanswered.");
                result = NotificationResult.None;
            }

            var matched = result.Match(request);
            _history.SetAnswer(entry.Id, matched.ActionId);

            return matched;
        }
        finally
        {
            _queue.Release();
        }
    }

    /// <inheritdoc />
    public async Task NotifyAsync(
        string text,
        NotificationSeverity severity = NotificationSeverity.Info,
        string? title = null,
        string source = "",
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var request = new NotificationRequest
        {
            Title = string.IsNullOrWhiteSpace(title) ? _localization["Notify.MessageTitle"] : title,
            Message = text,
            Severity = severity,
            Source = source,
        };

        // A plain message is recorded before it is shown, so the history also holds messages the
        // host could not display.
        _history.Add(new NotificationHistoryEntry
        {
            Title = request.Title,
            Message = request.Message,
            Severity = request.Severity,
            Source = request.Source,
        });

        try
        {
            await _notifications.NotifyAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Cancellation is a normal outcome; nothing to report.
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "The notification host failed while showing a message.");
        }
    }
}
