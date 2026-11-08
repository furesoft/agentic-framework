using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// The subset of the Telegram Bot API this application uses: long polling for updates, sending and
/// editing messages, sending media, downloading a file and the connection helpers.
/// </summary>
/// <remarks>
/// The API is intentionally free of business logic. It reports a failure through
/// <see cref="TelegramBotResult"/> instead of throwing, so the bridge can react (back off on a rate
/// limit, stop on a conflict) without exception plumbing.
/// </remarks>
public interface ITelegramBotApi : IDisposable
{
    /// <summary>Gets the token the instance was created with; used for change detection only.</summary>
    string TokenFingerprint { get; }

    /// <summary>
    /// Long-polls for updates. The call returns after <paramref name="timeoutSeconds"/> at the
    /// latest, which keeps a cancelled poller responsive.
    /// </summary>
    /// <param name="offset">Identifier of the first update to fetch; acknowledgements happen implicitly.</param>
    /// <param name="timeoutSeconds">Server-side long-polling timeout.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The parsed updates plus the outcome of the call.</returns>
    Task<TelegramPollResult> GetUpdatesAsync(
        long offset,
        int timeoutSeconds,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a webhook, which is required before long polling can work.</summary>
    Task<TelegramBotResult> DeleteWebhookAsync(CancellationToken cancellationToken = default);

    /// <summary>Reads the bot identity (name and username).</summary>
    Task<TelegramBotIdentity?> GetMeAsync(CancellationToken cancellationToken = default);

    /// <summary>Sends a message in Telegram's HTML parse mode.</summary>
    /// <param name="chatId">Target chat.</param>
    /// <param name="html">Message body, already escaped and within the length limit.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="onSent">Receives the identifier of the created message.</param>
    /// <param name="buttons">Optional inline buttons, laid out in one row.</param>
    /// <returns>The outcome; the created message identifier is delivered through <paramref name="onSent"/>.</returns>
    Task<TelegramBotResult> SendMessageAsync(
        long chatId,
        string html,
        CancellationToken cancellationToken = default,
        Action<long>? onSent = null,
        IReadOnlyList<TelegramInlineButton>? buttons = null);

    /// <summary>Edits a message that this bot sent before, optionally replacing its buttons.</summary>
    /// <param name="chatId">Target chat.</param>
    /// <param name="messageId">Message to edit.</param>
    /// <param name="html">New body.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="buttons">
    /// New buttons. Passing an empty list removes the keyboard, which is how an answered approval
    /// stops being clickable.
    /// </param>
    Task<TelegramBotResult> EditMessageTextAsync(
        long chatId,
        long messageId,
        string html,
        CancellationToken cancellationToken = default,
        IReadOnlyList<TelegramInlineButton>? buttons = null);

    /// <summary>Shows the "typing …" indicator; the indicator expires after a few seconds.</summary>
    Task<TelegramBotResult> SendChatActionAsync(
        long chatId,
        string action,
        CancellationToken cancellationToken = default);

    /// <summary>Uploads a picture.</summary>
    Task<TelegramBotResult> SendPhotoAsync(
        long chatId,
        Stream photo,
        string fileName,
        string? caption,
        CancellationToken cancellationToken = default);

    /// <summary>Uploads a voice note; Telegram only plays it as a voice note when it is OGG/Opus.</summary>
    Task<TelegramBotResult> SendVoiceAsync(
        long chatId,
        Stream voice,
        string fileName,
        string? caption,
        CancellationToken cancellationToken = default);

    /// <summary>Uploads an audio file that Telegram shows as a music player entry.</summary>
    Task<TelegramBotResult> SendAudioAsync(
        long chatId,
        Stream audio,
        string fileName,
        string? caption,
        CancellationToken cancellationToken = default);

    /// <summary>Acknowledges an inline button press, so the button stops showing a spinner.</summary>
    Task<TelegramBotResult> AnswerCallbackQueryAsync(
        string callbackQueryId,
        string? text,
        CancellationToken cancellationToken = default);

    /// <summary>Downloads a file to memory, or returns <see langword="null"/> when it is not available.</summary>
    Task<byte[]?> DownloadFileAsync(string fileId, CancellationToken cancellationToken = default);
}
