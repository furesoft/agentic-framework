using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default of <see cref="ITriggerDelivery"/>: there is no channel, so nothing is delivered.
/// </summary>
/// <remarks>
/// Registered with <c>TryAddSingleton</c>, which means a module such as the Telegram channel can
/// take the slot by registering its own implementation afterwards. The null object reports failure
/// instead of throwing, so a configured target on a build without channels only produces a warning
/// in the log.
/// </remarks>
public sealed class NullTriggerDelivery : ITriggerDelivery
{
    /// <inheritdoc />
    public Task<bool> DeliverAsync(
        string target,
        string title,
        string message,
        CancellationToken cancellationToken = default) => Task.FromResult(false);
}
