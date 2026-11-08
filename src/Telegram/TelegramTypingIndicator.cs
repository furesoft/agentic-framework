using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Sets the "typing …" status in a chat before a message the agent writes on its own.
/// </summary>
/// <remarks>
/// <para>
/// While the bot answers a message of the conversation, the bridge keeps a typing loop alive, so the
/// recipient sees the status the whole time. A message that the model sends proactively – a status
/// line from the desktop window or a trigger result – has no such run behind it, so the text would
/// appear out of nowhere. The sender therefore sets the status itself.
/// </para>
/// <para>
/// A status call is cosmetic: a chat action that Telegram rejects (or a chat that no longer exists)
/// never stops the message.
/// </para>
/// </remarks>
public static class TelegramTypingIndicator
{
    /// <summary>Telegram's action name for "the bot is writing".</summary>
    private const string TypingAction = "typing";

    /// <summary>
    /// Pause between the status and the message. Telegram keeps a chat action for five seconds and
    /// drops it once a message arrives, so sending both back to back would hide the indicator before
    /// the recipient could notice it.
    /// </summary>
    public static readonly TimeSpan LeadTime = TimeSpan.FromMilliseconds(750);

    /// <summary>
    /// Asks Telegram to show the typing status and waits <paramref name="leadTime"/>, so the status
    /// is visible before the text arrives.
    /// </summary>
    /// <param name="api">Bot API client the message is sent with.</param>
    /// <param name="chatId">Chat that should see the status.</param>
    /// <param name="logger">Optional logger for a rejected status call.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <param name="leadTime">Overrides <see cref="LeadTime"/>; mostly useful for tests.</param>
    public static async Task ShowAsync(
        ITelegramBotApi api,
        long chatId,
        ILogger? logger,
        CancellationToken cancellationToken,
        TimeSpan? leadTime = null)
    {
        ArgumentNullException.ThrowIfNull(api);

        try
        {
            var result = await api
                .SendChatActionAsync(chatId, TypingAction, cancellationToken)
                .ConfigureAwait(false);

            if (!result.Ok)
            {
                logger?.LogDebug(
                    "Telegram lehnte den Tipp-Status ab ({Code}): {Description}",
                    result.ErrorCode,
                    result.Description);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "Der Tipp-Status konnte nicht gesetzt werden.");

            // Without a status there is nothing to wait for.
            return;
        }

        var wait = leadTime ?? LeadTime;

        if (wait > TimeSpan.Zero)
        {
            await Task.Delay(wait, cancellationToken).ConfigureAwait(false);
        }
    }
}
