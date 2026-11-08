using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// The two kinds of file a chat message can carry.
/// </summary>
public enum ChatDraftKind
{
    /// <summary>A picture; it is stored as an attachment and read by a vision model or the OCR engine.</summary>
    Image = 0,

    /// <summary>A readable text file; its content travels inside the message text.</summary>
    Text = 1,
}

/// <summary>
/// A file the user attached to the next message but has not sent yet.
/// </summary>
/// <param name="FullPath">Absolute path of the file on this machine.</param>
/// <param name="FileName">Name as the user knows it.</param>
/// <param name="Kind">Whether the file is a picture or a text file.</param>
/// <param name="SizeBytes">Size in bytes at the time it was attached.</param>
public sealed record ChatAttachmentDraft(string FullPath, string FileName, ChatDraftKind Kind, long SizeBytes);

/// <summary>
/// The files a dropped or picked selection produced: what is accepted, what is refused, and whether
/// the per-message limit stopped the rest.
/// </summary>
/// <param name="Accepted">Files that can be attached.</param>
/// <param name="Rejected">Files that were refused, with the reason the user is shown.</param>
/// <param name="LimitReached">Whether more files existed than the message may carry.</param>
public sealed record ChatAttachmentPlan(
    IReadOnlyList<ChatAttachmentDraft> Accepted,
    IReadOnlyList<string> Rejected,
    bool LimitReached);

/// <summary>
/// Decides which dropped or picked files a chat message can carry and turns text files into a
/// single block of text.
/// </summary>
/// <remarks>
/// The rules live in the core instead of the view model because they are the part that is worth
/// testing: which extensions count as a picture, which as text, when a file is refused for its size,
/// and how much of a long text file still reaches the model.
/// </remarks>
public static class ChatAttachmentComposer
{
    /// <summary>How many files one message may carry.</summary>
    public const int MaxAttachments = 5;

    /// <summary>Largest picture that is stored and sent.</summary>
    public const long MaxImageBytes = 20L * 1024 * 1024;

    /// <summary>Largest text file that is read into the message.</summary>
    public const long MaxTextBytes = 2L * 1024 * 1024;

    /// <summary>How many characters of one text file reach the model; the rest is cut off.</summary>
    public const int MaxTextCharacters = 20_000;

    /// <summary>Extensions that are read as a picture.</summary>
    private static readonly string[] ImageExtensions =
    [
        ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp", ".tif", ".tiff",
    ];

    /// <summary>Extensions that are read as plain text.</summary>
    private static readonly string[] TextExtensions =
    [
        ".txt", ".md", ".markdown", ".json", ".xml", ".yml", ".yaml", ".csv", ".tsv", ".log",
        ".cs", ".ts", ".tsx", ".js", ".jsx", ".py", ".java", ".go", ".rs", ".rb", ".php",
        ".html", ".htm", ".css", ".scss", ".ini", ".cfg", ".conf", ".toml", ".ps1", ".sh",
        ".sql", ".axaml", ".xaml", ".csproj", ".props", ".targets", ".slnx", ".gitignore",
    ];

    /// <summary>Tells which kind of attachment a file would be.</summary>
    /// <param name="path">Path or file name; only the extension is inspected.</param>
    /// <returns>The kind, or <see langword="null"/> when the file type is not supported.</returns>
    public static ChatDraftKind? Classify(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var extension = Path.GetExtension(path);

        if (string.IsNullOrEmpty(extension) || extension.Length < 2)
        {
            return null;
        }

        if (Array.IndexOf(ImageExtensions, extension.ToLowerInvariant()) >= 0)
        {
            return ChatDraftKind.Image;
        }

        return Array.IndexOf(TextExtensions, extension.ToLowerInvariant()) >= 0
            ? ChatDraftKind.Text
            : null;
    }

    /// <summary>Determines the mime type of a picture from its extension.</summary>
    /// <param name="path">Path or file name of the file.</param>
    /// <returns>The mime type, or <c>application/octet-stream</c> when it is unknown.</returns>
    public static string MimeTypeFor(string path)
        => Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".tif" or ".tiff" => "image/tiff",
            _ => "image/jpeg",
        };

    /// <summary>Gets the glob patterns the file dialog offers.</summary>
    public static IReadOnlyList<string> SupportedPatterns
    {
        get
        {
            var patterns = new List<string>(ImageExtensions.Length + TextExtensions.Length);

            foreach (var extension in ImageExtensions)
            {
                patterns.Add("*" + extension);
            }

            foreach (var extension in TextExtensions)
            {
                patterns.Add("*" + extension);
            }

            return patterns;
        }
    }

    /// <summary>
    /// Sorts a dropped or picked selection into accepted and refused files, honouring the
    /// per-message limit.
    /// </summary>
    /// <param name="paths">Paths of the selected files.</param>
    /// <param name="alreadyAttached">How many files the message already carries.</param>
    /// <returns>The accepted files plus what was refused and why.</returns>
    public static ChatAttachmentPlan Prepare(IEnumerable<string>? paths, int alreadyAttached = 0)
    {
        var accepted = new List<ChatAttachmentDraft>();
        var rejected = new List<string>();
        var limitReached = false;

        if (paths is null)
        {
            return new ChatAttachmentPlan(accepted, rejected, limitReached);
        }

        foreach (var path in paths)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                continue;
            }

            var kind = Classify(path);

            if (kind is null)
            {
                rejected.Add(path);
                continue;
            }

            FileInfo info;

            try
            {
                info = new FileInfo(path);
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
            {
                rejected.Add(path);
                continue;
            }

            if (!info.Exists)
            {
                rejected.Add(path);
                continue;
            }

            var limit = kind == ChatDraftKind.Image ? MaxImageBytes : MaxTextBytes;

            if (info.Length > limit)
            {
                rejected.Add(path);
                continue;
            }

            if (alreadyAttached + accepted.Count >= MaxAttachments)
            {
                limitReached = true;
                break;
            }

            accepted.Add(new ChatAttachmentDraft(path, info.Name, kind.Value, info.Length));
        }

        return new ChatAttachmentPlan(accepted, rejected, limitReached);
    }

    /// <summary>
    /// Reads a text file into a labelled block the model can tell apart from the user's own words.
    /// </summary>
    /// <param name="path">Path of the text file.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The text, or <see langword="null"/> when the file cannot be read.</returns>
    public static async Task<string?> ReadTextAsync(string path, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            var text = await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);

            return Truncate(text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Collects the text of several text files into one block.</summary>
    /// <param name="drafts">Drafts whose text content is read.</param>
    /// <param name="headerFormat">
    /// Localized header of one block; receives the file name and nothing else.
    /// </param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The combined text, or <see langword="null"/> when no file yielded any.</returns>
    /// <remarks>
    /// The header is passed in instead of being built here so the core stays free of localized
    /// strings; the view model owns the wording.
    /// </remarks>
    public static async Task<string?> ComposeTextAsync(
        IEnumerable<ChatAttachmentDraft> drafts,
        string headerFormat,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(drafts);

        var builder = new StringBuilder();
        var written = false;

        foreach (var draft in drafts)
        {
            if (draft.Kind != ChatDraftKind.Text)
            {
                continue;
            }

            var text = await ReadTextAsync(draft.FullPath, cancellationToken).ConfigureAwait(false);

            if (text is null)
            {
                continue;
            }

            if (written)
            {
                builder.AppendLine().AppendLine();
            }

            builder.Append(string.Format(headerFormat, draft.FileName))
                .AppendLine()
                .Append(text);

            written = true;
        }

        return written ? builder.ToString() : null;
    }

    /// <summary>Cuts a long text down to <see cref="MaxTextCharacters"/>.</summary>
    /// <param name="text">The text to shorten.</param>
    /// <returns>The text, possibly shortened.</returns>
    public static string Truncate(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (text.Length <= MaxTextCharacters)
        {
            return text;
        }

        return text[..MaxTextCharacters];
    }
}
