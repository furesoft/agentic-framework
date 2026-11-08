using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Asks the user without an open chat. One place for both the kernel plugin (<c>Notify</c>) and
/// the trigger confirmation, so the single decision queue and the single history are shared.
/// </summary>
public interface IUserDecisionService
{
    /// <summary>
    /// Shows a question as a notification and waits for the pick. Questions are serialized: only
    /// one is visible at a time, so the user is never asked two things at once.
    /// </summary>
    /// <param name="question">Question text (already localized).</param>
    /// <param name="options">Selectable answers, in display order.</param>
    /// <param name="timeout">How long to wait; <see langword="null"/> uses the configured default.</param>
    /// <param name="source">Origin for the history, for example <c>Plugin</c> or <c>Trigger</c>.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The chosen option, or <see langword="null"/> when the user did not answer.</returns>
    Task<string?> AskAsync(
        string question,
        IReadOnlyList<string> options,
        TimeSpan? timeout = null,
        string source = "",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows a decision that carries identifiers and localized button texts, which is what the
    /// trigger confirmation needs: the caller decides what an answer means.
    /// </summary>
    /// <param name="request">The decision to show; must carry actions.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The chosen action, or <see cref="NotificationResult.None"/>.</returns>
    Task<NotificationResult> AskAsync(
        NotificationRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Shows a plain message and records it in the history.</summary>
    /// <param name="text">Message text (already localized).</param>
    /// <param name="severity">Urgency of the message.</param>
    /// <param name="title">Optional heading; a generic one is used when empty.</param>
    /// <param name="source">Origin for the history.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task NotifyAsync(
        string text,
        NotificationSeverity severity = NotificationSeverity.Info,
        string? title = null,
        string source = "",
        CancellationToken cancellationToken = default);
}
