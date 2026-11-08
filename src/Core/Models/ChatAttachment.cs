namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Kind of a file that travels with a chat message.
/// </summary>
public enum ChatAttachmentKind
{
    /// <summary>A picture; it can be shown to a vision model.</summary>
    Image = 0,

    /// <summary>An audio recording; it is kept for playback but never sent to the model as bytes.</summary>
    Audio = 1,
}

/// <summary>
/// A file that belongs to one chat message.
/// </summary>
/// <remarks>
/// Only the relative path is stored. A session document is portable between machines and the data
/// directory is configurable, so an absolute path would break the moment either changes; the
/// attachment store resolves the relative part against the current data directory.
/// </remarks>
public sealed class ChatAttachment
{
    /// <summary>Gets or sets the identifier, unique inside the session.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Gets or sets the name the sender used.</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>Gets or sets the mime type, e.g. <c>image/jpeg</c>.</summary>
    public string MimeType { get; set; } = "application/octet-stream";

    /// <summary>Gets or sets the kind of the file.</summary>
    public ChatAttachmentKind Kind { get; set; }

    /// <summary>Gets or sets the path relative to the attachments folder.</summary>
    public string RelativePath { get; set; } = string.Empty;

    /// <summary>Gets or sets the size in bytes.</summary>
    public long SizeBytes { get; set; }
}
