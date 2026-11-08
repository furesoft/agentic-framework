using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Grep-like content search over the workspace, so the model can find where something is written
/// instead of guessing file names or reading whole files.
/// </summary>
/// <remarks>
/// All paths are resolved relative to a single root directory; escapes (<c>..</c>, absolute paths
/// outside the root) are answered with a localized message instead of an exception. Binary files,
/// oversized files and the usual build-noise folders (<c>bin</c>, <c>obj</c>, <c>node_modules</c>,
/// <c>.git</c>, …) are skipped, because they would flood the context with useless hits.
/// <para>
/// Every function name contains a read verb and no write verb, so <c>ToolSafety</c> classifies the
/// whole plugin as read-only and no approval prompt appears.
/// </para>
/// </remarks>
public sealed class GrepPlugin
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Grep";

    /// <summary>Upper bound for the number of reported hits.</summary>
    public const int MaxResults = 60;

    /// <summary>Number of hits reported when the caller does not ask for fewer.</summary>
    public const int DefaultResults = 30;

    /// <summary>Upper bound for the context lines around a hit.</summary>
    public const int MaxContextLines = 3;

    /// <summary>Files larger than this are not searched; they are almost never source text.</summary>
    public const long MaxFileBytes = 2 * 1024 * 1024;

    /// <summary>Longer matching lines are shortened before they reach the model.</summary>
    public const int MaxLineCharacters = 240;

    /// <summary>Upper bound for the number of files one search visits.</summary>
    public const int MaxScannedFiles = 5000;

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(2);

    private static readonly string[] SkippedDirectories =
    [
        ".git",
        ".hg",
        ".svn",
        ".idea",
        ".vs",
        ".vscode",
        "__pycache__",
        "bin",
        "build",
        "dist",
        "node_modules",
        "obj",
        "packages",
        "target",
        "venv",
        ".venv",
    ];

    private const string DefaultNoMatch = "No match for '{0}'.";
    private const string DefaultTruncated = "Only the first {0} hits are shown; the search stopped early.";
    private const string DefaultInvalidPattern = "The pattern '{0}' is not a valid regular expression: {1}";
    private const string DefaultScopeMissing = "The folder '{0}' does not exist in the workspace.";
    private const string DefaultScopeDenied = "The path '{0}' points outside the workspace.";
    private const string DefaultCountTotals = "Total: {0} hits in {1} files, {2} files scanned.";

    private readonly string _root;
    private readonly StringComparison _pathComparison;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="GrepPlugin"/> class.</summary>
    /// <param name="rootDirectory">Directory the search is limited to.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public GrepPlugin(string rootDirectory, ILocalizationService? localization = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        _root = Path.GetFullPath(rootDirectory);
        _pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        _localization = localization;
    }

    /// <summary>Absolute root directory all searches are limited to.</summary>
    public string RootDirectory => _root;

    /// <summary>Searches the workspace and returns the matching lines.</summary>
    /// <param name="pattern">Text or regular expression to look for.</param>
    /// <param name="path">Optional subdirectory to search, relative to the root.</param>
    /// <param name="glob">Optional file name filter such as <c>*.cs</c>.</param>
    /// <param name="literal">When <see langword="true"/> the pattern is taken verbatim.</param>
    /// <param name="ignoreCase">When <see langword="false"/> the search respects case.</param>
    /// <param name="wholeWord">When <see langword="true"/> only whole words match.</param>
    /// <param name="contextLines">Lines of context around each hit, capped at <see cref="MaxContextLines"/>.</param>
    /// <param name="maxResults">Maximum number of hits, capped at <see cref="MaxResults"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// One line per hit in the form <c>path:line: text</c>, sorted by path and line number, with a
    /// localized hint when the hit limit was reached.
    /// </returns>
    [KernelFunction("grep_search")]
    [Description("Searches all text files of the workspace for a text or a regular expression and returns the matching lines as 'path:line: text'. Use it to find where something is defined or used instead of reading whole files. Binary files, files larger than 2 MB and build folders (bin, obj, node_modules, .git) are skipped.")]
    public string GrepSearch(
        [Description("Text or regular expression to look for, e.g. 'class ChatSessionStore'.")] string pattern,
        [Description("Optional subdirectory to search, relative to the workspace root.")] string? path = null,
        [Description("Optional file name filter, e.g. '*.cs' or '*.md'.")] string? glob = null,
        [Description("Set to true to search for the text verbatim instead of as a regular expression.")] bool literal = false,
        [Description("Set to false to respect upper and lower case; true is the default.")] bool ignoreCase = true,
        [Description("Set to true to match whole words only.")] bool wholeWord = false,
        [Description("Lines of context around each hit; at most 3 are added.")] int contextLines = 0,
        [Description("Maximum number of hits; at most 60 are reported.")] int maxResults = DefaultResults,
        CancellationToken cancellationToken = default)
    {
        var outcome = RunSearch(pattern, path, glob, literal, ignoreCase, wholeWord, maxResults, cancellationToken);

        if (outcome.Message is not null)
        {
            return outcome.Message;
        }

        if (outcome.Hits.Count == 0)
        {
            return Get("NoMatch", DefaultNoMatch, pattern);
        }

        var context = Math.Clamp(contextLines, 0, MaxContextLines);
        var builder = new StringBuilder();

        if (outcome.Truncated)
        {
            builder.AppendLine(Get("Truncated", DefaultTruncated, outcome.Hits.Count));
        }

        foreach (var hit in outcome.Hits)
        {
            AppendHit(builder, hit, context);
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Lists the files that contain at least one match.</summary>
    /// <param name="pattern">Text or regular expression to look for.</param>
    /// <param name="path">Optional subdirectory to search, relative to the root.</param>
    /// <param name="glob">Optional file name filter such as <c>*.cs</c>.</param>
    /// <param name="literal">When <see langword="true"/> the pattern is taken verbatim.</param>
    /// <param name="ignoreCase">When <see langword="false"/> the search respects case.</param>
    /// <param name="wholeWord">When <see langword="true"/> only whole words match.</param>
    /// <param name="maxResults">Maximum number of files, capped at <see cref="MaxResults"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One relative path per line, or a localized message when nothing matched.</returns>
    [KernelFunction("grep_list_files")]
    [Description("Lists the workspace files that contain a text or regular expression, one path per line. Use it when only the affected files matter and the matching lines would be noise.")]
    public string GrepListFiles(
        [Description("Text or regular expression to look for.")] string pattern,
        [Description("Optional subdirectory to search, relative to the workspace root.")] string? path = null,
        [Description("Optional file name filter, e.g. '*.cs'.")] string? glob = null,
        [Description("Set to true to search for the text verbatim instead of as a regular expression.")] bool literal = false,
        [Description("Set to false to respect upper and lower case; true is the default.")] bool ignoreCase = true,
        [Description("Set to true to match whole words only.")] bool wholeWord = false,
        [Description("Maximum number of files; at most 60 are reported.")] int maxResults = DefaultResults,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(maxResults, 1, MaxResults);
        var outcome = RunListFiles(pattern, path, glob, literal, ignoreCase, wholeWord, limit, cancellationToken);

        if (outcome.Message is not null)
        {
            return outcome.Message;
        }

        if (outcome.Files.Count == 0)
        {
            return Get("NoMatch", DefaultNoMatch, pattern);
        }

        var builder = new StringBuilder();

        if (outcome.Truncated)
        {
            builder.AppendLine(Get("Truncated", DefaultTruncated, limit));
        }

        foreach (var file in outcome.Files)
        {
            builder.AppendLine(file);
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Counts the matches per file.</summary>
    /// <param name="pattern">Text or regular expression to look for.</param>
    /// <param name="path">Optional subdirectory to search, relative to the root.</param>
    /// <param name="glob">Optional file name filter such as <c>*.cs</c>.</param>
    /// <param name="literal">When <see langword="true"/> the pattern is taken verbatim.</param>
    /// <param name="ignoreCase">When <see langword="false"/> the search respects case.</param>
    /// <param name="wholeWord">When <see langword="true"/> only whole words match.</param>
    /// <param name="maxResults">Maximum number of files, capped at <see cref="MaxResults"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// One line per file in the form <c>count path</c>, most matches first, followed by a total line.
    /// All matches are counted, so the numbers stay correct even when the file list is cut.
    /// </returns>
    [KernelFunction("grep_count")]
    [Description("Counts how often a text or regular expression appears per file and returns the counts, most matches first. Use it to find the file that deals with a topic most.")]
    public string GrepCount(
        [Description("Text or regular expression to look for.")] string pattern,
        [Description("Optional subdirectory to search, relative to the workspace root.")] string? path = null,
        [Description("Optional file name filter, e.g. '*.cs'.")] string? glob = null,
        [Description("Set to true to search for the text verbatim instead of as a regular expression.")] bool literal = false,
        [Description("Set to false to respect upper and lower case; true is the default.")] bool ignoreCase = true,
        [Description("Set to true to match whole words only.")] bool wholeWord = false,
        [Description("Maximum number of files; at most 60 are reported.")] int maxResults = DefaultResults,
        CancellationToken cancellationToken = default)
    {
        var counted = RunCount(pattern, path, glob, literal, ignoreCase, wholeWord, cancellationToken);

        if (counted.Message is not null)
        {
            return counted.Message;
        }

        if (counted.PerFile.Count == 0)
        {
            return Get("NoMatch", DefaultNoMatch, pattern);
        }

        var limit = Math.Clamp(maxResults, 1, MaxResults);
        var builder = new StringBuilder();

        foreach (var entry in counted.PerFile.Take(limit))
        {
            builder.Append(entry.Value.ToString(CultureInfo.CurrentCulture))
                .Append(' ')
                .AppendLine(entry.Key);
        }

        builder.AppendLine(Get(
            "CountTotals",
            DefaultCountTotals,
            counted.TotalHits,
            counted.PerFile.Count,
            counted.ScannedFiles));

        return builder.ToString().TrimEnd();
    }

    private SearchOutcome RunSearch(
        string pattern,
        string? relativePath,
        string? glob,
        bool literal,
        bool ignoreCase,
        bool wholeWord,
        int maxResults,
        CancellationToken cancellationToken)
    {
        var outcome = new SearchOutcome();

        if (!TryBuildRegex(pattern, literal, ignoreCase, wholeWord, out var regex, out var error))
        {
            outcome.Message = error;
            return outcome;
        }

        if (!TryResolveScope(relativePath, out var scope, out var scopeError))
        {
            outcome.Message = scopeError;
            return outcome;
        }

        var limit = Math.Clamp(maxResults, 1, MaxResults);

        foreach (var file in EnumerateSearchableFiles(scope, glob, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            outcome.ScannedFiles++;

            var lines = TryReadLines(file);
            if (lines is null)
            {
                continue;
            }

            for (var index = 0; index < lines.Length; index++)
            {
                if (!regex!.IsMatch(lines[index]))
                {
                    continue;
                }

                if (outcome.Hits.Count >= limit)
                {
                    outcome.Truncated = true;
                    return outcome;
                }

                outcome.Hits.Add(new Hit(
                    NormalizePath(Path.GetRelativePath(_root, file)),
                    index + 1,
                    lines,
                    index));
            }
        }

        return outcome;
    }

    private ListOutcome RunListFiles(
        string pattern,
        string? relativePath,
        string? glob,
        bool literal,
        bool ignoreCase,
        bool wholeWord,
        int limit,
        CancellationToken cancellationToken)
    {
        var outcome = new ListOutcome();

        if (!TryBuildRegex(pattern, literal, ignoreCase, wholeWord, out var regex, out var error))
        {
            outcome.Message = error;
            return outcome;
        }

        if (!TryResolveScope(relativePath, out var scope, out var scopeError))
        {
            outcome.Message = scopeError;
            return outcome;
        }

        foreach (var file in EnumerateSearchableFiles(scope, glob, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var lines = TryReadLines(file);
            if (lines is null)
            {
                continue;
            }

            if (!lines.Any(line => regex!.IsMatch(line)))
            {
                continue;
            }

            if (outcome.Files.Count >= limit)
            {
                outcome.Truncated = true;
                return outcome;
            }

            outcome.Files.Add(NormalizePath(Path.GetRelativePath(_root, file)));
        }

        outcome.Files.Sort(StringComparer.OrdinalIgnoreCase);
        return outcome;
    }

    private CountOutcome RunCount(
        string pattern,
        string? relativePath,
        string? glob,
        bool literal,
        bool ignoreCase,
        bool wholeWord,
        CancellationToken cancellationToken)
    {
        var outcome = new CountOutcome();

        if (!TryBuildRegex(pattern, literal, ignoreCase, wholeWord, out var regex, out var error))
        {
            outcome.Message = error;
            return outcome;
        }

        if (!TryResolveScope(relativePath, out var scope, out var scopeError))
        {
            outcome.Message = scopeError;
            return outcome;
        }

        foreach (var file in EnumerateSearchableFiles(scope, glob, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();
            outcome.ScannedFiles++;

            var lines = TryReadLines(file);
            if (lines is null)
            {
                continue;
            }

            var count = 0;
            foreach (var line in lines)
            {
                count += regex!.Matches(line).Count;
            }

            if (count == 0)
            {
                continue;
            }

            outcome.TotalHits += count;
            outcome.Counts[NormalizePath(Path.GetRelativePath(_root, file))] = count;
        }

        foreach (var entry in outcome.Counts
                     .OrderByDescending(entry => entry.Value)
                     .ThenBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase))
        {
            outcome.PerFile.Add(entry);
        }

        return outcome;
    }

    private bool TryBuildRegex(
        string pattern,
        bool literal,
        bool ignoreCase,
        bool wholeWord,
        out Regex? regex,
        out string? error)
    {
        regex = null;
        error = null;

        if (string.IsNullOrWhiteSpace(pattern))
        {
            error = Get("InvalidPattern", DefaultInvalidPattern, pattern, "empty");
            return false;
        }

        var expression = literal ? Regex.Escape(pattern) : pattern;

        if (wholeWord)
        {
            expression = $@"\b(?:{expression})\b";
        }

        var options = RegexOptions.CultureInvariant;

        if (ignoreCase)
        {
            options |= RegexOptions.IgnoreCase;
        }

        try
        {
            regex = new Regex(expression, options, RegexTimeout);
            return true;
        }
        catch (ArgumentException ex)
        {
            error = Get("InvalidPattern", DefaultInvalidPattern, pattern, ex.Message);
            return false;
        }
    }

    private bool TryResolveScope(string? relativePath, out string scope, out string? error)
    {
        error = null;

        try
        {
            scope = ResolvePath(string.IsNullOrWhiteSpace(relativePath) ? "." : relativePath);
        }
        catch (UnauthorizedAccessException)
        {
            scope = _root;
            error = Get("ScopeDenied", DefaultScopeDenied, relativePath ?? ".");
            return false;
        }

        if (!Directory.Exists(scope))
        {
            error = Get("ScopeMissing", DefaultScopeMissing, relativePath ?? ".");
            return false;
        }

        return true;
    }

    private IEnumerable<string> EnumerateSearchableFiles(string scope, string? glob, CancellationToken cancellationToken)
    {
        var filter = string.IsNullOrWhiteSpace(glob) ? null : glob.Trim();
        var visited = 0;

        foreach (var file in EnumerateFilesSafely(scope, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (++visited > MaxScannedFiles)
            {
                yield break;
            }

            if (filter is not null && !MatchesGlob(filter, file))
            {
                continue;
            }

            yield return file;
        }
    }

    private IEnumerable<string> EnumerateFilesSafely(string scope, CancellationToken cancellationToken)
    {
        var pending = new Stack<string>();
        pending.Push(scope);

        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var current = pending.Pop();
            string[] files;
            string[] directories;

            try
            {
                files = Directory.GetFiles(current);
                directories = Directory.GetDirectories(current);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            Array.Sort(files, StringComparer.OrdinalIgnoreCase);

            foreach (var file in files)
            {
                yield return file;
            }

            Array.Sort(directories, StringComparer.OrdinalIgnoreCase);

            // Reverse so the alphabetical order survives the LIFO stack.
            for (var index = directories.Length - 1; index >= 0; index--)
            {
                var directory = directories[index];

                if (SkippedDirectories.Contains(Path.GetFileName(directory), StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                pending.Push(directory);
            }
        }
    }

    private bool MatchesGlob(string filter, string fullPath)
    {
        var name = Path.GetFileName(fullPath);

        if (FileSystemName.MatchesSimpleExpression(filter, name, ignoreCase: true))
        {
            return true;
        }

        var relative = NormalizePath(Path.GetRelativePath(_root, fullPath));
        return FileSystemName.MatchesSimpleExpression(filter, relative, ignoreCase: true);
    }

    private static string[]? TryReadLines(string file)
    {
        try
        {
            var info = new FileInfo(file);

            if (info.Length > MaxFileBytes || LooksBinary(file))
            {
                return null;
            }

            return File.ReadAllLines(file);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
    }

    private static bool LooksBinary(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            var buffer = new byte[4096];
            var read = stream.Read(buffer, 0, buffer.Length);

            for (var index = 0; index < read; index++)
            {
                if (buffer[index] == 0)
                {
                    return true;
                }
            }

            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    private static void AppendHit(StringBuilder builder, Hit hit, int contextLines)
    {
        builder.Append(hit.RelativePath)
            .Append(':')
            .Append(hit.Line)
            .Append(": ")
            .AppendLine(Shorten(hit.Text));

        if (contextLines == 0)
        {
            return;
        }

        var from = Math.Max(0, hit.Index - contextLines);
        var to = Math.Min(hit.Lines.Length - 1, hit.Index + contextLines);

        for (var cursor = from; cursor <= to; cursor++)
        {
            if (cursor == hit.Index)
            {
                continue;
            }

            builder.Append("  ")
                .Append(cursor + 1)
                .Append(": ")
                .AppendLine(Shorten(hit.Lines[cursor]));
        }
    }

    private static string Shorten(string line)
    {
        var trimmed = line.TrimEnd();

        return trimmed.Length <= MaxLineCharacters
            ? trimmed
            : trimmed[..MaxLineCharacters] + "…";
    }

    private static string NormalizePath(string path)
        => path.Replace('\\', '/');

    private string ResolvePath(string relativePath)
    {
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

    private string Get(string suffix, string fallback, params object?[] arguments)
    {
        var key = $"Plugin.BuiltIn.Grep.{suffix}";

        if (_localization is null)
        {
            return string.Format(CultureInfo.CurrentCulture, fallback, arguments);
        }

        // The service returns the key itself when the resource is missing.
        var value = _localization[key];

        if (string.IsNullOrWhiteSpace(value) || value == key)
        {
            return string.Format(CultureInfo.CurrentCulture, fallback, arguments);
        }

        return _localization.Get(key, arguments);
    }

    private readonly record struct Hit(string RelativePath, int Line, string[] Lines, int Index)
    {
        public string Text => Lines[Index];
    }

    private sealed class SearchOutcome
    {
        public List<Hit> Hits { get; } = [];

        public int ScannedFiles { get; set; }

        public bool Truncated { get; set; }

        public string? Message { get; set; }
    }

    private sealed class CountOutcome
    {
        public Dictionary<string, int> Counts { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<KeyValuePair<string, int>> PerFile { get; } = [];

        public int ScannedFiles { get; set; }

        public int TotalHits { get; set; }

        public string? Message { get; set; }
    }

    private sealed class ListOutcome
    {
        public List<string> Files { get; } = [];

        public bool Truncated { get; set; }

        public string? Message { get; set; }
    }
}
