using System.Text.Json;
namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Translates Bot API JSON into the models the channel works with. Kept separate from the HTTP
/// client so the parsing rules can be tested against captured payloads.
/// </summary>
public static class TelegramUpdateParser
{
    /// <summary>Reads the <c>result</c> array of a <c>getUpdates</c> answer.</summary>
    /// <param name="root">Root element of the answer.</param>
    /// <returns>The updates that carry a message or a callback query, in arrival order.</returns>
    public static IReadOnlyList<TelegramIncomingMessage> ParseUpdates(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("result", out var result) ||
            result.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var messages = new List<TelegramIncomingMessage>(result.GetArrayLength());

        foreach (var update in result.EnumerateArray())
        {
            var parsed = ParseUpdate(update);

            if (parsed is not null)
            {
                messages.Add(parsed);
            }
        }

        return messages;
    }

    /// <summary>Reads one update object.</summary>
    /// <param name="update">The update element.</param>
    /// <returns>The translated update, or <see langword="null"/> when it carries nothing to handle.</returns>
    public static TelegramIncomingMessage? ParseUpdate(JsonElement update)
    {
        if (update.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var message = new TelegramIncomingMessage
        {
            UpdateId = ReadLong(update, "update_id") ?? 0,
        };

        if (update.TryGetProperty("callback_query", out var callback) &&
            callback.ValueKind == JsonValueKind.Object)
        {
            message.CallbackQueryId = ReadString(callback, "id");
            message.CallbackData = ReadString(callback, "data");

            if (callback.TryGetProperty("from", out var callbackFrom))
            {
                message.UserId = ReadLong(callbackFrom, "id") ?? 0;
                message.UserName = ReadSenderName(callbackFrom);
                message.LanguageCode = ReadString(callbackFrom, "language_code");
            }

            if (callback.TryGetProperty("message", out var callbackMessage) &&
                callbackMessage.ValueKind == JsonValueKind.Object &&
                callbackMessage.TryGetProperty("chat", out var callbackChat))
            {
                message.ChatId = ReadLong(callbackChat, "id") ?? 0;
                message.ChatTitle = ReadString(callbackChat, "title");
                message.CallbackMessageId = ReadLong(callbackMessage, "message_id") ?? 0;
            }

            return string.IsNullOrEmpty(message.CallbackQueryId) ? null : message;
        }

        if (!update.TryGetProperty("message", out var payload) ||
            payload.ValueKind != JsonValueKind.Object)
        {
            // Edited messages, channel posts and polling bookkeeping updates are ignored on purpose:
            // the channel answers messages, it does not mirror a mailbox.
            return null;
        }

        if (payload.TryGetProperty("chat", out var chat))
        {
            message.ChatId = ReadLong(chat, "id") ?? 0;
            message.ChatTitle = ReadString(chat, "title");
        }

        if (payload.TryGetProperty("from", out var from))
        {
            message.UserId = ReadLong(from, "id") ?? 0;
            message.UserName = ReadSenderName(from);
            message.LanguageCode = ReadString(from, "language_code");
        }

        message.Text = ReadString(payload, "text");
        message.Caption = ReadString(payload, "caption");

        ReadMedia(payload, message);

        return message.ChatId == 0 ? null : message;
    }

    private static void ReadMedia(JsonElement payload, TelegramIncomingMessage message)
    {
        if (payload.TryGetProperty("photo", out var photo) &&
            photo.ValueKind == JsonValueKind.Array &&
            photo.GetArrayLength() > 0)
        {
            // Telegram sends several sizes of the same picture; the last one is the largest.
            var largest = photo[photo.GetArrayLength() - 1];

            message.Media = TelegramMediaKind.Photo;
            message.FileId = ReadString(largest, "file_id");
            message.FileSize = ReadLong(largest, "file_size");
            message.MimeType = "image/jpeg";
            return;
        }

        if (TryReadFile(payload, "document", TelegramMediaKind.Document, message))
        {
            return;
        }

        if (TryReadFile(payload, "voice", TelegramMediaKind.Voice, message))
        {
            return;
        }

        if (TryReadFile(payload, "audio", TelegramMediaKind.Audio, message))
        {
            return;
        }

        TryReadFile(payload, "video_note", TelegramMediaKind.VideoNote, message);
    }

    private static bool TryReadFile(
        JsonElement payload,
        string property,
        TelegramMediaKind kind,
        TelegramIncomingMessage message)
    {
        if (!payload.TryGetProperty(property, out var file) || file.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        message.Media = kind;
        message.FileId = ReadString(file, "file_id");
        message.FileName = ReadString(file, "file_name");
        message.MimeType = ReadString(file, "mime_type");
        message.FileSize = ReadLong(file, "file_size");

        return true;
    }

    private static string? ReadSenderName(JsonElement sender)
    {
        var first = ReadString(sender, "first_name");
        var last = ReadString(sender, "last_name");
        var user = ReadString(sender, "username");

        var name = string.Join(' ', new[] { first, last }.Where(static part => !string.IsNullOrWhiteSpace(part)));

        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        return string.IsNullOrWhiteSpace(user) ? null : user;
    }

    private static string? ReadString(JsonElement element, string property)
        => element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static long? ReadLong(JsonElement element, string property)
        => element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number &&
           value.TryGetInt64(out var number)
            ? number
            : null;
}
