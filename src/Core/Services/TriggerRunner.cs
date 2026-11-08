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
    private readonly ILogger<TriggerRunner>? _logger;

    private readonly ConcurrentDictionary<string, ChatSession> _sessions =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly ConcurrentDictionary<string, byte> _running =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Initializes a new instance of the <see cref="TriggerRunner"/> class.</summary>
    public TriggerRunner(
        Func<ISemanticKernelService> kernel,
        IAgentConfigStore agents,
        IUserDecisionService decisions,
        ILocalizationService localization,
        ITriggerRunLog log,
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

            if (trigger.ConfirmationMode != TriggerConfirmationMode.Silent)
            {
                await NotifyResultAsync(trigger, summary, NotificationSeverity.Success, cancellationToken)
                    .ConfigureAwait(false);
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

            return Finish(record, TriggerRunOutcome.Failed, message);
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
