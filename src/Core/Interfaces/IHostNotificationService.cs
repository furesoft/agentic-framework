using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Shows notifications of the running application and collects the answer of a decision.
/// </summary>
/// <remarks>
/// Every implementation must accept calls from any thread - the trigger scheduler and the kernel
/// run in the background - and must never throw: a notification that cannot be displayed is a log
/// entry, not an error that takes a conversation down.
/// </remarks>
public interface IHostNotificationService
{
    /// <summary>Shows a notification and waits for the answer of a decision.</summary>
    /// <param name="request">What to display; validated before it reaches a host.</param>
    /// <param name="cancellationToken">Cancels the wait and reports <see cref="NotificationResult.None"/>.</param>
    /// <returns>
    /// The chosen action for a decision, <see cref="NotificationResult.None"/> for a plain message,
    /// a dismissal or a timeout.
    /// </returns>
    Task<NotificationResult> NotifyAsync(
        NotificationRequest request,
        CancellationToken cancellationToken = default);
}
