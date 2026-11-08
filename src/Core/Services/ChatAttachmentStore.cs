using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Stores message attachments in <c>&lt;data directory&gt;/attachments/&lt;session id&gt;/</c>.
/// </summary>
/// <remarks>
/// Files are written under a generated name and the original name is kept in the model, so two
/// messages that both send <c>photo.jpg</c> do not overwrite each other. A write failure is reported
/// as <see langword="null"/> by the caller's contract: a lost attachment must not lose the message.
/// </remarks>
public sealed class ChatAttachmentStore : IChatAttachmentStore
{
    private readonly Func<string> _dataDirectory;

    /// <summary>Initializes a new instance of the <see cref="ChatAttachmentStore"/> class.</summary>
    /// <param name="dataDirectory">Returns the current data directory.</param>
    public ChatAttachmentStore(Func<string> dataDirectory)
    {
        ArgumentNullException.ThrowIfNull(dataDirectory);

        _dataDirectory = dataDirectory;
    }

    /// <inheritdoc />
    public string RootPath => Path.Combine(_dataDirectory(), "attachments");

    /// <inheritdoc />
    public async Task<ChatAttachment?> SaveAsync(
        Stream content,
        string fileName,
        string mimeType,
        ChatAttachmentKind kind,
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        try
        {
            var safeSession = Sanitize(sessionId);
            var extension = Path.GetExtension(fileName);

            if (string.IsNullOrWhiteSpace(extension))
            {
                extension = ExtensionFromMime(mimeType, kind);
            }

            var id = Guid.NewGuid().ToString("N");
            var relative = Path.Combine(safeSession, id + extension);
            var full = Path.Combine(RootPath, relative);

            Directory.CreateDirectory(Path.GetDirectoryName(full)!);

            await using (var target = File.Create(full))
            {
                await content.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
            }

            return new ChatAttachment
            {
                Id = id,
                FileName = string.IsNullOrWhiteSpace(fileName) ? id + extension : fileName,
                MimeType = mimeType,
                Kind = kind,
                RelativePath = relative,
                SizeBytes = new FileInfo(full).Length,
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public string GetFullPath(ChatAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);

        return Path.Combine(RootPath, attachment.RelativePath);
    }

    /// <inheritdoc />
    public bool Exists(ChatAttachment attachment)
    {
        ArgumentNullException.ThrowIfNull(attachment);

        return !string.IsNullOrWhiteSpace(attachment.RelativePath) && File.Exists(GetFullPath(attachment));
    }

    /// <inheritdoc />
    public void DeleteSession(string sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        try
        {
            var folder = Path.Combine(RootPath, Sanitize(sessionId));

            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A leftover file costs disk space, not correctness.
        }
    }

    private static string Sanitize(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var builder = new System.Text.StringBuilder(value.Length);

        foreach (var character in value)
        {
            builder.Append(Array.IndexOf(invalid, character) >= 0 ? '_' : character);
        }

        return builder.Length == 0 ? "session" : builder.ToString();
    }

    private static string ExtensionFromMime(string mimeType, ChatAttachmentKind kind)
        => mimeType switch
        {
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            "image/jpeg" => ".jpg",
            "audio/ogg" => ".ogg",
            "audio/mpeg" => ".mp3",
            "audio/wav" or "audio/x-wav" => ".wav",
            _ => kind == ChatAttachmentKind.Image ? ".jpg" : ".bin",
        };
}
