using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// File access for Semantic Kernel — strictly limited to a single root directory.
/// All paths are resolved relative to the root; escapes (<c>..</c>, absolute paths)
/// raise an <see cref="UnauthorizedAccessException"/>.
/// </summary>
public sealed class FileIOPlugin
{
    /// <summary>Upper bound for the number of hits <c>search_files</c> reports.</summary>
    public const int MaxSearchHits = 20;

    /// <summary>Upper bound for the text of a single hit, including its context lines.</summary>
    public const int MaxSearchHitCharacters = 400;

    /// <summary>Files larger than this are not searched, they are almost never source text.</summary>
    public const long MaxSearchFileBytes = 1024 * 1024;

    /// <summary>Pictures larger than this are not sent to the user; 20 MB is plenty for a screenshot.</summary>
    public const long MaxImageBytes = 20 * 1024 * 1024;

    private readonly string _root;
    private readonly StringComparison _pathComparison;
    private readonly ILocalizationService? _localization;

    public FileIOPlugin(string rootDirectory, ILocalizationService? localization = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        _root = Path.GetFullPath(rootDirectory);
        _pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        _localization = localization;
    }

    /// <summary>Absolute root directory all operations are limited to.</summary>
    public string RootDirectory => _root;

    /// <summary>Reads a UTF-8 text file.</summary>
    [KernelFunction("read_text")]
    [Description("Reads a UTF-8 text file and returns its content. The path must be relative to the plugin workspace root.")]
    public async Task<string> ReadTextAsync(
        [Description("Path relative to the workspace root, e.g. 'notes/todo.md'.")] string relativePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(relativePath);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"File not found: '{relativePath}'.", fullPath);
        }

        return await File.ReadAllTextAsync(fullPath, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Writes a UTF-8 text file and creates missing directories.</summary>
    [KernelFunction("write_text")]
    [Description("Writes UTF-8 text to a file, creating missing directories. The path must be relative to the plugin workspace root.")]
    public async Task<bool> WriteTextAsync(
        [Description("Path relative to the workspace root, e.g. 'notes/todo.md'.")] string relativePath,
        [Description("Complete text content to write.")] string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        var fullPath = ResolvePath(relativePath);
        var directory = Path.GetDirectoryName(fullPath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(fullPath, content, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>Lists the entries of a directory relative to the root.</summary>
    [KernelFunction("list_files")]
    [Description("Lists files and directories relative to the plugin workspace root. Returns an empty list when the directory does not exist.")]
    public IReadOnlyList<string> ListFiles(
        [Description("Optional directory path relative to the workspace root; omit or use '.' for the root itself.")] string? relativePath = null)
    {
        var fullPath = ResolvePath(string.IsNullOrWhiteSpace(relativePath) ? "." : relativePath);

        if (!Directory.Exists(fullPath))
        {
            return [];
        }

        return Directory
            .EnumerateFileSystemEntries(fullPath)
            .Select(entry => Path.GetRelativePath(_root, entry))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Checks whether a file or directory exists.</summary>
    [KernelFunction("path_exists")]
    [Description("Checks whether a file or directory exists inside the plugin workspace root.")]
    public bool PathExists(
        [Description("Path relative to the workspace root.")] string relativePath)
    {
        var fullPath = ResolvePath(relativePath);
        return File.Exists(fullPath) || Directory.Exists(fullPath);
    }

    /// <summary>Deletes a file (directories are never deleted).</summary>
    [KernelFunction("delete_file")]
    [Description("Deletes a single file inside the plugin workspace root. Directories are never deleted. Returns true when a file was removed.")]
    public bool DeleteFile(
        [Description("Path relative to the workspace root.")] string relativePath)
    {
        var fullPath = ResolvePath(relativePath);

        if (Directory.Exists(fullPath))
        {
            throw new UnauthorizedAccessException($"Refusing to delete directory '{relativePath}'; only files can be deleted.");
        }

        if (!File.Exists(fullPath))
        {
            return false;
        }

        File.Delete(fullPath);
        return true;
    }

    /// <summary>
    /// Searches the workspace for a regular expression and reports the matching lines.
    /// </summary>
    /// <param name="pattern">.NET regular expression, matched case-insensitively.</param>
    /// <param name="glob">Optional file name filter such as <c>*.cs</c>.</param>
    /// <param name="maxResults">Maximum number of hits, capped at <see cref="MaxSearchHits"/>.</param>
    /// <param name="contextLines">Lines of context around each hit, capped at three.</param>
    /// <returns>
    /// One line per hit in the form <c>path:line: text</c>, sorted by path and line number. A
    /// localized hint is appended when the hit limit was reached.
    /// </returns>
    [KernelFunction("search_files")]
    [Description("Searches all text files of the workspace for a regular expression. Use it instead of guessing a file name or reading whole files. Binary files and files larger than 1 MB are skipped. Returns matching lines as 'path:line: text', sorted by path and line.")]
    public IReadOnlyList<string> SearchFiles(
        [Description("Regular expression to search for, matched case-insensitively.")] string pattern,
        [Description("Optional file name filter, e.g. '*.cs' or '*.md'.")] string? glob = null,
        [Description("Maximum number of hits; at most 20 are reported.")] int maxResults = MaxSearchHits,
        [Description("Lines of context around each hit; at most 3 are added.")] int contextLines = 0)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pattern);

        var hits = Math.Clamp(maxResults, 1, MaxSearchHits);
        var context = Math.Clamp(contextLines, 0, 3);
        var regex = new System.Text.RegularExpressions.Regex(
            pattern,
            System.Text.RegularExpressions.RegexOptions.IgnoreCase
                | System.Text.RegularExpressions.RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(2));

        var results = new List<string>();
        var truncated = false;

        foreach (var file in EnumerateSearchableFiles(glob))
        {
            string[] lines;

            try
            {
                lines = File.ReadAllLines(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            if (lines.Any(static line => line.Contains('\0')))
            {
                continue;
            }

            for (var index = 0; index < lines.Length; index++)
            {
                if (!regex.IsMatch(lines[index]))
                {
                    continue;
                }

                if (results.Count >= hits)
                {
                    truncated = true;
                    break;
                }

                var relative = Path.GetRelativePath(_root, file);
                var text = BuildHitText(
                    relative,
                    lines,
                    index,
                    context,
                    Math.Max(1, index + 1));

                results.Add(text.Length <= MaxSearchHitCharacters
                    ? text
                    : text[..MaxSearchHitCharacters]);
            }

            if (truncated)
            {
                break;
            }
        }

        results.Sort(StringComparer.OrdinalIgnoreCase);

        if (truncated)
        {
            results.Add(_localization?.Get("Plugin.BuiltIn.FileIO.SearchLimit", hits)
                ?? $"Only the first {hits} hits are shown.");
        }

        return results;
    }

    /// <summary>Reads a line range of a text file, so the model can page through a long file.</summary>
    /// <param name="relativePath">Path relative to the workspace root.</param>
    /// <param name="startLine">First line to return, one-based.</param>
    /// <param name="lineCount">Number of lines to return, capped at 2 000.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The requested lines prefixed with their line number, one per line.</returns>
    [KernelFunction("read_file_range")]
    [Description("Reads a range of lines from a text file in the workspace and prefixes every line with its number. Use it for long files instead of reading the whole file.")]
    public async Task<string> ReadFileRangeAsync(
        [Description("Path relative to the workspace root.")] string relativePath,
        [Description("First line to return, starting at 1.")] int startLine = 1,
        [Description("Number of lines to return; at most 2000 are returned.")] int lineCount = 200,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(relativePath);

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"File not found: '{relativePath}'.", fullPath);
        }

        var first = Math.Max(1, startLine);
        var count = Math.Clamp(lineCount, 1, 2000);

        var lines = await File.ReadAllLinesAsync(fullPath, cancellationToken).ConfigureAwait(false);

        if (first > lines.Length)
        {
            return string.Empty;
        }

        var last = Math.Min(lines.Length, first + count - 1);
        var builder = new System.Text.StringBuilder();

        for (var index = first; index <= last; index++)
        {
            builder.Append(index).Append(": ").AppendLine(lines[index - 1]);
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Sends a picture from the workspace to the user.</summary>
    /// <param name="relativePath">Path of the picture relative to the workspace root.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A localized sentence telling whether the picture reached the user.</returns>
    [KernelFunction("send_image")]
    [Description("Sends a picture file from the workspace to the user. Use it after creating or finding an image, for example a chart or a screenshot saved to disk. Works with every model, including models that cannot read images.")]
    public async Task<string> SendImageAsync(
        [Description("Path of the picture relative to the workspace root, e.g. 'artifacts/chart.png'.")] string relativePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(relativePath);

        if (!File.Exists(fullPath))
        {
            return _localization?.Get("Plugin.BuiltIn.FileIO.ImageNotFound", relativePath)
                ?? $"No picture found at '{relativePath}'.";
        }

        var mimeType = ResolveImageMimeType(fullPath);

        if (mimeType is null)
        {
            return _localization?.Get("Plugin.BuiltIn.FileIO.NotAnImage", relativePath)
                ?? $"'{relativePath}' is not a picture this plugin can send. Supported: png, jpg, gif, webp, bmp.";
        }

        if (new FileInfo(fullPath).Length > MaxImageBytes)
        {
            return _localization?.Get("Plugin.BuiltIn.FileIO.ImageTooLarge", relativePath, MaxImageBytes / (1024 * 1024))
                ?? $"'{relativePath}' is too large to send; the limit is {MaxImageBytes / (1024 * 1024)} MB.";
        }

        var data = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);

        if (!ToolImageScope.Publish(data, mimeType, Path.GetFileName(fullPath)))
        {
            return _localization?.Get("Plugin.BuiltIn.FileIO.ImageDeliveryUnavailable", relativePath)
                ?? $"This channel cannot deliver pictures, so '{relativePath}' could not be sent.";
        }

        return _localization?.Get("Plugin.BuiltIn.FileIO.ImageSent", relativePath)
            ?? $"The picture '{relativePath}' was sent to the user. Do not describe its content; just confirm it arrived.";
    }

    private static string? ResolveImageMimeType(string fullPath) => Path
        .GetExtension(fullPath)
        .ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        _ => null,
    };

    private IEnumerable<string> EnumerateSearchableFiles(string? glob)
    {
        if (!Directory.Exists(_root))
        {
            return [];
        }

        var filter = string.IsNullOrWhiteSpace(glob) ? null : glob.Trim();

        return Directory
            .EnumerateFiles(_root, "*", SearchOption.AllDirectories)
            .Where(file => filter is null
                || System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(
                    filter,
                    Path.GetFileName(file),
                    ignoreCase: true))
            .Where(file =>
            {
                try
                {
                    return new FileInfo(file).Length <= MaxSearchFileBytes;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    return false;
                }
            })
            .Order(StringComparer.OrdinalIgnoreCase);
    }

    private static string BuildHitText(
        string relativePath,
        string[] lines,
        int index,
        int contextLines,
        int lineNumber)
    {
        if (contextLines == 0)
        {
            return $"{relativePath}:{lineNumber}: {lines[index]}";
        }

        var builder = new System.Text.StringBuilder();
        builder.Append(relativePath).Append(':').Append(lineNumber).Append(": ")
            .Append(lines[index]);

        var from = Math.Max(0, index - contextLines);
        var to = Math.Min(lines.Length - 1, index + contextLines);

        for (var cursor = from; cursor <= to; cursor++)
        {
            if (cursor == index)
            {
                continue;
            }

            builder.Append('\n').Append("  ").Append(cursor + 1).Append(": ").Append(lines[cursor]);
        }

        return builder.ToString();
    }

    private string ResolvePath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        var candidate = Path.GetFullPath(Path.Combine(_root, relativePath));

        if (!IsInsideRoot(candidate))
        {
            throw new UnauthorizedAccessException(
                $"Path '{relativePath}' resolves outside the plugin workspace root.");
        }

        return candidate;
    }

    private bool IsInsideRoot(string fullPath)
    {
        if (fullPath.Equals(_root, _pathComparison))
        {
            return true;
        }

        var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar)
            ? _root
            : _root + Path.DirectorySeparatorChar;

        return fullPath.StartsWith(rootWithSeparator, _pathComparison);
    }
}
