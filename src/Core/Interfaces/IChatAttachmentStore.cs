using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Stores the files that belong to chat messages in a folder below the data directory.
/// </summary>
public interface IChatAttachmentStore
{
    /// <summary>Gets the absolute path of the attachments folder.</summary>
    string RootPath { get; }

    /// <summary>Writes one file and returns the attachment that describes it.</summary>
    /// <param name="content">File content; the stream is not disposed.</param>
    /// <param name="fileName">Name used by the sender, used for the extension and the display.</param>
    /// <param name="mimeType">Mime type reported by the sender.</param>
    /// <param name="kind">Whether the file is a picture or an audio recording.</param>
    /// <param name="sessionId">Session the file belongs to; only used to group the folder.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored attachment, or <see langword="null"/> when writing failed.</returns>
    Task<ChatAttachment?> SaveAsync(
        Stream content,
        string fileName,
        string mimeType,
        ChatAttachmentKind kind,
        string sessionId,
        CancellationToken cancellationToken = default);

    /// <summary>Resolves the absolute path of an attachment.</summary>
    /// <param name="attachment">The attachment.</param>
    /// <returns>The full path, whether or not the file still exists.</returns>
    string GetFullPath(ChatAttachment attachment);

    /// <summary>Gets a value indicating whether the file of an attachment is still on disk.</summary>
    /// <param name="attachment">The attachment.</param>
    /// <returns><see langword="true"/> when the file can be opened.</returns>
    bool Exists(ChatAttachment attachment);

    /// <summary>Deletes every file of a session; called when the session itself is removed.</summary>
    /// <param name="sessionId">Session whose files are no longer referenced.</param>
    void DeleteSession(string sessionId);
}
