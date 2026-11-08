using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Delivers the result of a trigger run to a channel outside the desktop window, for example a
/// Telegram chat.
/// </summary>
/// <remarks>
/// The core knows nothing about the transport: it only passes the neutral target string that the
/// user configured (see <see cref="Models.TriggerDeliveryTarget"/>) and a ready-made title and body.
/// A channel that does not exist - the headless test host, for instance - is represented by
/// <see cref="Services.NullTriggerDelivery"/>, which reports the delivery as failed instead of
/// throwing, so an automation never dies because of a transport.
/// </remarks>
public interface ITriggerDelivery
{
    /// <summary>Sends one trigger result.</summary>
    /// <param name="target">Target string as stored on the trigger, e.g. <c>telegram:12345</c>.</param>
    /// <param name="title">Plain-text title of the report.</param>
    /// <param name="message">Plain-text body of the report.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see langword="true"/> when the channel accepted the message.</returns>
    Task<bool> DeliverAsync(
        string target,
        string title,
        string message,
        CancellationToken cancellationToken = default);
}
