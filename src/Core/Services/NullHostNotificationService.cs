using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Fallback host: used when the application layer has not replaced it. A headless host has no
/// surface to show a toast on, so every notification ends unanswered.
/// </summary>
public sealed class NullHostNotificationService : IHostNotificationService
{
    /// <inheritdoc />
    public Task<NotificationResult> NotifyAsync(
        NotificationRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(NotificationResult.None);
}
