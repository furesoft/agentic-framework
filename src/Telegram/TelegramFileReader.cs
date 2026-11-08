using System;
using System.Text;
using AvaloniaAgentWorkspace.Core.Services;

namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// What the channel can do with a document that arrives through Telegram.
/// </summary>
public enum TelegramFileKind
{
    /// <summary>The type is not readable here; the user gets a hint instead of a download.</summary>
    Unsupported = 0,

    /// <summary>A text file whose content travels inside the message.</summary>
    Text = 1,
}

/// <summary>
/// Decides which files sent to the bot reach the agent and turns a text file into a block the model
/// can tell apart from the user's own words.
/// </summary>
/// <remarks>
/// <para>
/// The rules live here instead of inside the bridge because they are the part worth testing: which
/// extensions count as text, how a file is decoded when the sender used a Windows code page, and
/// when a file is refused for its size. The Telegram project is referenced by the test project, so
/// these decisions stay verifiable without a running bot.
/// </para>
/// <para>
/// Only plain text is read. A PDF or a Word document would need an extraction library, so it is
/// refused with a localized hint - silently forwarding binary bytes would make the answer look
/// wrong to the user.
/// </para>
/// </remarks>
public static class TelegramFileReader
{
    /// <summary>Largest text file that is read; larger files do not fit into a useful prompt.</summary>
    public const long MaxTextBytes = ChatAttachmentComposer.MaxTextBytes;

    /// <summary>Largest document the Bot API hands out for a download.</summary>
    public const long MaxDocumentBytes = 20L * 1024 * 1024;

    /// <summary>Mime type fragments of a container format that may carry text but is not text.</summary>
    private static readonly string[] OfficeMarkers =
    [
        "officedocument", "wordprocessingml", "spreadsheetml", "presentationml",
        "ms-word", "ms-excel", "ms-powerpoint", "zip", "pdf",
    ];

    /// <summary>Mime type fragments that describe plain text without a <c>text/</c> prefix.</summary>
    private static readonly string[] TextMarkers =
    [
        "json", "xml", "yaml", "x-sh", "javascript", "x-powershell", "x-python", "x-httpd-php",
    ];

    /// <summary>Tells how a document is handled.</summary>
    /// <param name="fileName">Name Telegram reported for the file.</param>
    /// <param name="mimeType">Mime type Telegram reported for the file.</param>
    /// <returns>The handling, or <see cref="TelegramFileKind.Unsupported"/>.</returns>
    public static TelegramFileKind Classify(string? fileName, string? mimeType)
    {
        // A document without a name is the normal case for a picture sent "as file"; the mime type
        // carries the rest of the information, so both signals are combined.
        var byName = ChatAttachmentComposer.Classify(fileName);

        if (byName == ChatDraftKind.Text)
        {
            return TelegramFileKind.Text;
        }

        return LooksLikeText(mimeType) ? TelegramFileKind.Text : TelegramFileKind.Unsupported;
    }

    /// <summary>Gets the size limit that applies to a kind of file.</summary>
    /// <param name="kind">The kind of file.</param>
    /// <returns>The limit in bytes.</returns>
    public static long LimitFor(TelegramFileKind kind) => kind switch
    {
        TelegramFileKind.Text => MaxTextBytes,
        _ => MaxDocumentBytes,
    };

    /// <summary>
    /// Decodes the bytes of a text file and shortens them to what still fits into a prompt.
    /// </summary>
    /// <param name="bytes">Content of the file.</param>
    /// <returns>The text, or <see langword="null"/> when the content is not text.</returns>
    /// <remarks>
    /// A file from a Windows machine is often not UTF-8; encodings are therefore tried in the order
    /// byte order mark, UTF-8 and finally Latin-1, which never fails and keeps umlauts readable.
    /// </remarks>
    public static string? DecodeText(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
        {
            return null;
        }

        // A UTF-16 file is full of NUL bytes by design, so the binary check only applies when no
        // such byte order mark announces a wide encoding.
        if (!HasUtf16Bom(bytes) && HasBinaryContent(bytes))
        {
            return null;
        }

        string text;

        try
        {
            using var reader = new StreamReader(
                new MemoryStream(bytes, writable: false),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
                detectEncodingFromByteOrderMarks: true);

            text = reader.ReadToEnd();
        }
        catch (DecoderFallbackException)
        {
            text = Encoding.Latin1.GetString(bytes);
        }

        // A byte order mark the reader did not consume would show up as a stray character in the
        // prompt, so it is removed before the text is measured.
        text = text.TrimStart('\uFEFF');

        return string.IsNullOrWhiteSpace(text) ? null : ChatAttachmentComposer.Truncate(text);
    }

    /// <summary>
    /// Puts a file name and its content into one block, so the model sees which text belongs to
    /// which file when several are sent.
    /// </summary>
    /// <param name="headerFormat">Localized header; receives the file name.</param>
    /// <param name="fileName">Name of the file.</param>
    /// <param name="text">Already decoded content.</param>
    /// <returns>The block, or <see langword="null"/> when there is nothing to send.</returns>
    public static string? ComposeBlock(string headerFormat, string? fileName, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var name = string.IsNullOrWhiteSpace(fileName) ? "file.txt" : fileName!;

        return string.Format(headerFormat, name) + Environment.NewLine + text;
    }

    /// <summary>Tells whether a mime type describes plain text.</summary>
    /// <param name="mimeType">Mime type to inspect.</param>
    /// <returns><see langword="true"/> for <c>text/*</c> and a few well-known text types.</returns>
    private static bool LooksLikeText(string? mimeType)
    {
        if (string.IsNullOrWhiteSpace(mimeType))
        {
            return false;
        }

        var value = mimeType.Trim();

        if (value.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // An Office file announces itself as "...openxmlformats-officedocument..."; the "xml" inside
        // that name must not be mistaken for a text type.
        if (OfficeMarkers.Any(marker => value.Contains(marker, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return TextMarkers.Any(marker => value.Contains(marker, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Tells whether the file starts with a UTF-16 byte order mark, little or big endian.
    /// </summary>
    /// <param name="bytes">Content of the file.</param>
    /// <returns><see langword="true"/> when a wide encoding is announced.</returns>
    private static bool HasUtf16Bom(byte[] bytes)
        => bytes.Length >= 2 &&
           ((bytes[0] == 0xFF && bytes[1] == 0xFE) || (bytes[0] == 0xFE && bytes[1] == 0xFF));

    /// <summary>
    /// Tells whether the bytes look like binary content, which is not worth sending to a model.
    /// </summary>
    /// <param name="bytes">Content of the file.</param>
    /// <returns><see langword="true"/> when a NUL byte appears in the head of the file.</returns>
    private static bool HasBinaryContent(byte[] bytes)
    {
        var length = Math.Min(bytes.Length, 8_000);

        for (var index = 0; index < length; index++)
        {
            if (bytes[index] == 0)
            {
                return true;
            }
        }

        return false;
    }
}
