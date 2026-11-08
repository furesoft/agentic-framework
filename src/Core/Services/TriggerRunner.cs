using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Runs one trigger and reports what happened. Every run goes through the normal chat path, so the
/// permission check and the approval level of the session apply unchanged.
/// </summary>
/// <remarks>
/// The conversation of a trigger is kept in memory: a background automation must not write into the
/// chat history file the chat page owns, and the memory is enough for the agent to remember what it
/// did minutes ago. Only the last <see cref="MaxHistoryMessages"/> messages are carried over.
/// </remarks>
public sealed class TriggerRunner : ITriggerRunner
{
    /// <summary>Identifier of the action that approves a run.</summary>
    public const string RunActionId = "run";

    /// <summary>Identifier of the action that skips a run.</summary>
    public const string SkipActionId = "skip";

    /// <summary>Number of history messages kept per trigger.</summary>
    public const int MaxHistoryMessages = 20;

    // Resolved lazily: the kernel builds its plugins through the trigger service, which in turn
    // owns this runner. Depending on the kernel eagerly would close that cycle and hang the
    // service provider on the first resolution.
    private readonly Func<ISemanticKernelService> _kernel;
    private readonly IAgentConfigStore _agents;
    private readonly IUserDecisionService _decisions;
    private readonly ILocalizationService _localization;
    private readonly ITriggerRunLog _log;
    private readonly ITriggerDelivery? _delivery;
    private readonly ILogger<TriggerRunner>? _logger;

    private readonly ConcurrentDictionary<string, ChatSession> _sessions =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly ConcurrentDictionary<string, byte> _running =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Initializes a new instance of the <see cref="TriggerRunner"/> class.</summary>
    /// <param name="kernel">Late-bound access to the kernel, to keep the cycle closed.</param>
    /// <param name="agents">Source of the agent configurations.</param>
    /// <param name="decisions">Notifications and approvals of the host.</param>
    /// <param name="localization">Localization service.</param>
    /// <param name="log">Log of the recent runs.</param>
    /// <param name="delivery">
    /// Optional channel for reports outside the application; <see langword="null"/> disables it.
    /// </param>
    /// <param name="logger">Logger of the runner.</param>
    public TriggerRunner(
        Func<ISemanticKernelService> kernel,
        IAgentConfigStore agents,
        IUserDecisionService decisions,
        ILocalizationService localization,
        ITriggerRunLog log,
        ITriggerDelivery? delivery = null,
        ILogger<TriggerRunner>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(decisions);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(log);

        _kernel = kernel;
        _agents = agents;
        _decisions = decisions;
        _localization = localization;
        _log = log;
        _delivery = delivery;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler<TriggerRunRecord>? RunCompleted;

    /// <inheritdoc />
    public bool IsRunning(string triggerId) =>
        !string.IsNullOrEmpty(triggerId) && _running.ContainsKey(triggerId);

    /// <inheritdoc />
    public async Task<TriggerRunRecord> RunAsync(
        AgentTrigger trigger,
        TriggerRunCause cause,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        var record = new TriggerRunRecord
        {
            TriggerId = trigger.Id,
            TriggerName = trigger.Name,
            Cause = cause,
        };

        if (!_running.TryAdd(trigger.Id, 0))
        {
            return Finish(record, TriggerRunOutcome.Skipped, _localization["Trigger.Run.AlreadyRunning"]);
        }

        _log.Add(record);

        try
        {
            var agents = _agents.Load();
            var issues = TriggerValidator.Validate(trigger, agents.Select(agent => agent.Id));

            if (issues.Count > 0)
            {
                var text = string.Join(
                    " ",
                    issues.Select(issue => _localization[issue.MessageKey]));

                return Finish(record, TriggerRunOutcome.Invalid, text);
            }

            var approval = await AskForConfirmationAsync(trigger, cancellationToken).ConfigureAwait(false);

            if (approval is not null)
            {
                return Finish(record, approval.Value.Outcome, approval.Value.Message);
            }

            var agentConfig = ResolveAgent(agents, trigger.AgentId);
            var session = _sessions.GetOrAdd(trigger.Id, _ =>
            {
                var created = ChatSession.CreateEmpty(agentConfig?.Id);
                created.Title = trigger.Name;
                created.HasCustomTitle = true;
                return created;
            });

            var userMessage = new ChatMessageModel
            {
                Role = ChatRole.User,
                Content = trigger.Prompt,
                AuthorName = trigger.Name,
            };

            session.Messages.Add(userMessage);
            TrimHistory(session);

            var answer = await _kernel()
                .SendAsync(
                    session.Messages.ToList(),
                    agentConfig,
                    cancellationToken,
                    new ToolApprovalContext(session.Id, session.ToolApprovalMode))
                .ConfigureAwait(false);

            session.Messages.Add(new ChatMessageModel
            {
                Role = ChatRole.Assistant,
                Content = answer,
                AuthorName = agentConfig?.Name,
            });
            session.Touch();
            TrimHistory(session);

            var summary = Excerpt(answer, 400);

            var finished = Finish(record, TriggerRunOutcome.Succeeded, summary);

            // A start or stop run is bookkeeping the user is sitting in front of: an extra
            // confirmation on top of what the agent itself does would arrive as a second,
            // redundant message. Errors are still reported below - a silent failure is worse.
            if (!IsLifecycleTrigger(trigger))
            {
                if (trigger.ConfirmationMode != TriggerConfirmationMode.Silent)
                {
                    await NotifyResultAsync(trigger, summary, NotificationSeverity.Success, cancellationToken)
                        .ConfigureAwait(false);
                }

                // The delivered report carries the full answer, not the excerpt used inside the app.
                await DeliverResultAsync(trigger, answer, cancellationToken).ConfigureAwait(false);
            }

            return finished;
        }
        catch (OperationCanceledException)
        {
            return Finish(record, TriggerRunOutcome.Failed, _localization["Trigger.Run.Cancelled"]);
        }
        catch (Exception exception)
        {
            _logger?.LogError(exception, "Trigger '{TriggerId}' failed.", trigger.Id);

            var message = exception.Message;

            await NotifyResultAsync(trigger, message, NotificationSeverity.Error, CancellationToken.None)
                .ConfigureAwait(false);

            var failed = Finish(record, TriggerRunOutcome.Failed, message);
            await DeliverResultAsync(trigger, message, CancellationToken.None).ConfigureAwait(false);

            return failed;
        }
        finally
        {
            _running.TryRemove(trigger.Id, out _);
        }
    }

    /// <summary>Asks the user before the run when the trigger requires it.</summary>
    /// <returns>
    /// <see langword="null"/> when the run may proceed, otherwise the outcome and message to record.
    /// </returns>
    private async Task<(TriggerRunOutcome Outcome, string Message)?> AskForConfirmationAsync(
        AgentTrigger trigger,
        CancellationToken cancellationToken)
    {
        if (trigger.ConfirmationMode != TriggerConfirmationMode.Confirm)
        {
            return null;
        }

        var request = new NotificationRequest
        {
            Title = _localization["Trigger.Decision.Title"],
            Message = _localization.Get("Trigger.Decision.Message", trigger.Name),
            Severity = NotificationSeverity.Warning,
            Source = trigger.Id,
            RequiresDecision = true,
            Actions =
            [
                new NotificationAction(RunActionId, _localization["Trigger.Decision.Run"]),
                new NotificationAction(SkipActionId, _localization["Trigger.Decision.Skip"]),
            ],
        };

        var result = await _decisions.AskAsync(request, cancellationToken).ConfigureAwait(false);

        if (string.Equals(result.ActionId, RunActionId, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return string.Equals(result.ActionId, SkipActionId, StringComparison.OrdinalIgnoreCase)
            ? (TriggerRunOutcome.Rejected, _localization["Trigger.Run.Rejected"])
            : (TriggerRunOutcome.TimedOut, _localization["Trigger.Run.TimedOut"]);
    }

    /// <summary>
    /// Tells whether <paramref name="trigger"/> fires only once around the start or the end of the
    /// application.
    /// </summary>
    /// <remarks>
    /// Those runs accompany the application lifecycle and the user is present while they happen, so
    /// the result is not pushed anywhere: a report of "the agent answered" would only repeat what the
    /// run itself was asked to do.
    /// </remarks>
    private static bool IsLifecycleTrigger(AgentTrigger trigger) =>
        trigger.Kind is TriggerKind.Startup or TriggerKind.Shutdown;

    private Task NotifyResultAsync(
        AgentTrigger trigger,
        string message,
        NotificationSeverity severity,
        CancellationToken cancellationToken) =>
        _decisions.NotifyAsync(
            message,
            severity,
            _localization.Get("Trigger.Notification.Title", trigger.Name),
            trigger.Id,
            cancellationToken);

    /// <summary>
    /// Sends the finished run to the channel configured on the trigger, when there is one.
    /// </summary>
    /// <remarks>
    /// The channel is independent of the confirmation mode: "silent" only means "no desktop
    /// notification", not "no report at all". A refused delivery is logged instead of failing the
    /// run - a broken transport must never look like a broken automation. Only the bare text of the
    /// run is delivered: no automation name and no "this is a result" framing, so the message reads
    /// like a normal answer of the agent.
    /// </remarks>
    private async Task DeliverResultAsync(
        AgentTrigger trigger,
        string message,
        CancellationToken cancellationToken)
    {
        if (_delivery is null || string.IsNullOrWhiteSpace(trigger.DeliveryTarget) || string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        try
        {
            var sent = await _delivery
                .DeliverAsync(trigger.DeliveryTarget!, string.Empty, message, cancellationToken)
                .ConfigureAwait(false);

            if (!sent)
            {
                _logger?.LogWarning(
                    "Trigger '{TriggerId}' konnte nicht an '{Target}' zugestellt werden.",
                    trigger.Id,
                    trigger.DeliveryTarget);
            }
        }
        catch (OperationCanceledException)
        {
            // A cancelled run is still a finished run; the log entry already says so.
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(
                exception,
                "Zustellung des Triggers '{TriggerId}' an '{Target}' ist fehlgeschlagen.",
                trigger.Id,
                trigger.DeliveryTarget);
        }
    }

    private static AgentConfig? ResolveAgent(IReadOnlyList<AgentConfig> agents, string? agentId)
    {
        if (!string.IsNullOrWhiteSpace(agentId))
        {
            var match = agents.FirstOrDefault(agent =>
                string.Equals(agent.Id, agentId, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                return match;
            }
        }

        return agents.Count > 0 ? agents[0] : null;
    }

    private static void TrimHistory(ChatSession session)
    {
        var excess = session.Messages.Count - MaxHistoryMessages;

        if (excess > 0)
        {
            session.Messages.RemoveRange(0, excess);
        }
    }

    private static string Excerpt(string text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var trimmed = text.Trim();

        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength] + "…";
    }

    private TriggerRunRecord Finish(TriggerRunRecord record, TriggerRunOutcome outcome, string? message)
    {
        record.Outcome = outcome;
        record.Message = message;
        record.FinishedAt = DateTimeOffset.UtcNow;

        _log.NotifyUpdated();
        RunCompleted?.Invoke(this, record);

        return record;
    }
}
