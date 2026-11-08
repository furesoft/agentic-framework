using System;
using System.Globalization;

namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Media type of a Telegram message that is not plain text.
/// </summary>
public enum TelegramMediaKind
{
    /// <summary>The message carries no file.</summary>
    None = 0,

    /// <summary>A compressed photo (<c>message.photo</c>), always an image.</summary>
    Photo = 1,

    /// <summary>A document; its mime type decides whether it is a picture or something else.</summary>
    Document = 2,

    /// <summary>A voice note recorded in the Telegram app (OGG/Opus).</summary>
    Voice = 3,

    /// <summary>An audio file sent as music or as a file.</summary>
    Audio = 4,

    /// <summary>A round video note; treated like a voice message for transcription.</summary>
    VideoNote = 5,
}

/// <summary>
/// One Telegram update translated into the terms of this application. Everything the channel needs
/// is here, so the poller and the bridge never touch JSON.
/// </summary>
/// <remarks>
/// A <c>callback_query</c> (an inline button press) arrives through the same list as a message, with
/// <see cref="CallbackData"/> set and no chat text. This keeps the loop single-queue, which makes the
/// ordering of a question and its answer deterministic.
/// </remarks>
public sealed class TelegramIncomingMessage
{
    /// <summary>Gets or sets the update identifier, used for the persisted offset.</summary>
    public long UpdateId { get; set; }

    /// <summary>Gets or sets the identifier of the chat the message belongs to.</summary>
    public long ChatId { get; set; }

    /// <summary>Gets or sets the identifier of the sending user.</summary>
    public long UserId { get; set; }

    /// <summary>Gets or sets the display name of the sender as shown in the session title.</summary>
    public string? UserName { get; set; }

    /// <summary>Gets or sets the title of a group, supergroup or channel; empty for a private chat.</summary>
    public string? ChatTitle { get; set; }

    /// <summary>Gets or sets the UI language of the client, e.g. <c>de</c> or <c>en-US</c>.</summary>
    public string? LanguageCode { get; set; }

    /// <summary>Gets or sets the message text, including a command such as <c>/new</c>.</summary>
    public string? Text { get; set; }

    /// <summary>Gets or sets the caption of a media message.</summary>
    public string? Caption { get; set; }

    /// <summary>Gets or sets the media kind.</summary>
    public TelegramMediaKind Media { get; set; }

    /// <summary>Gets or sets the Bot API file id of the media, if any.</summary>
    public string? FileId { get; set; }

    /// <summary>Gets or sets the original file name, when Telegram reports one.</summary>
    public string? FileName { get; set; }

    /// <summary>Gets or sets the mime type of the media, when Telegram reports one.</summary>
    public string? MimeType { get; set; }

    /// <summary>Gets or sets the reported file size in bytes, used for the download limit.</summary>
    public long? FileSize { get; set; }

    /// <summary>Gets or sets the identifier of the pressed inline button.</summary>
    public string? CallbackQueryId { get; set; }

    /// <summary>Gets or sets the payload of the pressed inline button.</summary>
    public string? CallbackData { get; set; }

    /// <summary>
    /// Gets or sets the id of the message that carried the pressed button; <c>0</c> when Telegram did
    /// not report one (an inline-mode result, for example). The channel rewrites that message with
    /// the outcome of the press.
    /// </summary>
    public long CallbackMessageId { get; set; }

    /// <summary>Gets a value indicating whether the update is an inline button press.</summary>
    public bool IsCallbackQuery => !string.IsNullOrEmpty(CallbackQueryId);

    /// <summary>Gets a value indicating whether the message carries a file to download.</summary>
    public bool HasMedia => Media != TelegramMediaKind.None && !string.IsNullOrEmpty(FileId);

    /// <summary>Gets a value indicating whether the media is a picture.</summary>
    public bool IsImage => Media switch
    {
        TelegramMediaKind.Photo => true,
        TelegramMediaKind.Document => MimeType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) == true,
        _ => false,
    };

    /// <summary>Gets a value indicating whether the media is audio that can be transcribed.</summary>
    public bool IsAudio => Media
        is TelegramMediaKind.Voice
        or TelegramMediaKind.Audio
        or TelegramMediaKind.VideoNote;

    /// <summary>
    /// Gets the command of the message without the leading slash and without a bot suffix, lower
    /// cased; <see langword="null"/> when the text is no command.
    /// </summary>
    public string? Command
    {
        get
        {
            var value = Text?.Trim();

            if (string.IsNullOrEmpty(value) || value[0] != '/')
            {
                return null;
            }

            var firstSpace = value.IndexOf(' ', StringComparison.Ordinal);
            var token = firstSpace < 0 ? value[1..] : value[1..firstSpace];
            var at = token.IndexOf('@', StringComparison.Ordinal);

            if (at >= 0)
            {
                token = token[..at];
            }

            return token.ToLower(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Gets the text after the command, or the plain message text.</summary>
    public string CommandArguments
    {
        get
        {
            var value = Text?.Trim() ?? string.Empty;

            if (Command is null)
            {
                return value;
            }

            var firstSpace = value.IndexOf(' ', StringComparison.Ordinal);
            return firstSpace < 0 ? string.Empty : value[(firstSpace + 1)..].Trim();
        }
    }

    /// <summary>Gets the best available text: the message text or the caption of the media.</summary>
    public string? EffectiveText =>
        !string.IsNullOrWhiteSpace(Text) ? Text : Caption;
}
