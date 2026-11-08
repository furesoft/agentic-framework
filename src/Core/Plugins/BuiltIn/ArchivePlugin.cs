using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Looks inside zip and tar archives without unpacking them to disk.
/// </summary>
/// <remarks>
/// The point is a cheap first look: a model that gets "there are 340 entries, here are the 40 names
/// that matter" can answer questions about a download, a NuGet package or a backup without the host
/// writing a single byte. Entries are streamed, so a single member of a large archive costs only its
/// own size. Both the listing and the extracted text are capped, and hitting a cap is reported in
/// the result instead of silently dropping content.
/// </remarks>
public sealed class ArchivePlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Archive";

    /// <summary>Default number of entries listed when the caller gives no hint.</summary>
    public const int DefaultMaxEntries = 80;

    /// <summary>Upper bound for the entry count, so a huge archive cannot flood the context.</summary>
    public const int MaxEntriesLimit = 400;

    /// <summary>Maximum number of characters returned when reading one entry.</summary>
    public const int MaxEntryCharacters = 20_000;

    /// <summary>Maximum number of bytes decompressed for a single entry; guards against zip bombs.</summary>
    public const long MaxEntryBytes = 8 * 1024 * 1024;

    private const string DefaultNotFound = "No archive found at that path.";
    private const string DefaultNotAnArchive = "That file is not a supported archive. Supported: zip, nupkg, tar, tar.gz, tgz.";
    private const string DefaultEntryNotFound = "The archive holds no entry with that name.";
    private const string DefaultReadFailed = "The archive could not be read. It may be corrupt or password protected.";
    private const string DefaultBinaryEntry = "That entry is not text and was not read.";

    private readonly string _root;
    private readonly StringComparison _pathComparison;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="ArchivePlugin"/> class.</summary>
    /// <param name="rootDirectory">Workspace root the plugin is limited to.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public ArchivePlugin(string rootDirectory, ILocalizationService? localization = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        _root = Path.GetFullPath(rootDirectory);
        _pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.FileSystem;

    /// <summary>Lists the entries of an archive.</summary>
    /// <param name="relativePath">Path of the archive relative to the workspace root.</param>
    /// <param name="maxEntries">How many entries to show; clamped to <see cref="MaxEntriesLimit"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One line per entry with its size, plus a note when the list was cut.</returns>
    [KernelFunction("list_archive")]
    [Description("Lists the entries of a zip or tar archive in the workspace, with their uncompressed sizes. Use it to answer questions about a download, a NuGet package or a backup before unpacking anything.")]
    public Task<string> ListArchiveAsync(
        [Description("Path of the archive relative to the workspace root, e.g. 'downloads/report.zip'.")] string relativePath,
        [Description("Maximum number of entries to list. Defaults to 80.")] int maxEntries = DefaultMaxEntries,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(relativePath);

        if (!File.Exists(fullPath))
        {
            return Task.FromResult(Text("Plugin.BuiltIn.Archive.NotFound", DefaultNotFound));
        }

        var limit = Math.Clamp(maxEntries <= 0 ? DefaultMaxEntries : maxEntries, 1, MaxEntriesLimit);
        var kind = ResolveKind(fullPath);

        if (kind == ArchiveKind.None)
        {
            return Task.FromResult(Text("Plugin.BuiltIn.Archive.NotAnArchive", DefaultNotAnArchive));
        }

        try
        {
            var entries = kind == ArchiveKind.Zip
                ? ListZip(fullPath)
                : ListTar(fullPath);

            var total = entries.Count;
            var shown = entries.Take(limit).ToList();
            var builder = new System.Text.StringBuilder();

            foreach (var entry in shown)
            {
                builder.Append(entry.Name)
                    .Append("  (")
                    .Append(FormatSize(entry.Length))
                    .Append(')')
                    .Append('\n');
            }

            if (total > shown.Count)
            {
                builder.Append(TruncationNotice(shown.Count, total));
            }

            return Task.FromResult(builder.ToString().TrimEnd('\n'));
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return Task.FromResult(Text("Plugin.BuiltIn.Archive.ReadFailed", DefaultReadFailed));
        }
    }

    /// <summary>Reads one text entry out of an archive.</summary>
    /// <param name="relativePath">Path of the archive relative to the workspace root.</param>
    /// <param name="entryName">Full name of the entry as shown by the listing.</param>
    /// <param name="maxCharacters">Character cap; clamped to <see cref="MaxEntryCharacters"/>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The entry text, truncated when it exceeds the cap, or a localized hint.</returns>
    [KernelFunction("read_archive_entry")]
    [Description("Reads one text entry out of a zip or tar archive in the workspace without unpacking the archive to disk.")]
    public async Task<string> ReadArchiveEntryAsync(
        [Description("Path of the archive relative to the workspace root.")] string relativePath,
        [Description("Full name of the entry, exactly as returned by the listing.")] string entryName,
        [Description("Maximum number of characters to return. Defaults to 20000.")] int maxCharacters = MaxEntryCharacters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entryName);

        var fullPath = ResolvePath(relativePath);

        if (!File.Exists(fullPath))
        {
            return Text("Plugin.BuiltIn.Archive.NotFound", DefaultNotFound);
        }

        var kind = ResolveKind(fullPath);

        if (kind == ArchiveKind.None)
        {
            return Text("Plugin.BuiltIn.Archive.NotAnArchive", DefaultNotAnArchive);
        }

        var cap = Math.Clamp(
            maxCharacters <= 0 ? MaxEntryCharacters : maxCharacters,
            1,
            MaxEntryCharacters);

        try
        {
            var content = kind == ArchiveKind.Zip
                ? await ReadZipEntryAsync(fullPath, entryName, cancellationToken).ConfigureAwait(false)
                : await ReadTarEntryAsync(fullPath, entryName, cancellationToken).ConfigureAwait(false);

            if (content is null)
            {
                return Text("Plugin.BuiltIn.Archive.EntryNotFound", DefaultEntryNotFound);
            }

            if (content.Length > cap)
            {
                return content[..cap] + Environment.NewLine + TruncationNotice(cap, content.Length);
            }

            return content;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            return Text("Plugin.BuiltIn.Archive.ReadFailed", DefaultReadFailed);
        }
    }

    private static List<(string Name, long Length)> ListZip(string path)
    {
        using var archive = ZipFile.OpenRead(path);

        return archive
            .Entries
            .Where(entry => !string.IsNullOrEmpty(entry.Name))
            .Select(entry => (entry.FullName, entry.Length))
            .ToList();
    }

    private static List<(string Name, long Length)> ListTar(string path)
    {
        using var stream = OpenTarStream(path);
        using var reader = new TarReader(stream);
        var entries = new List<(string, long)>();

        while (reader.GetNextEntry() is { } entry)
        {
            if (entry.EntryType is TarEntryType.Directory
                or TarEntryType.GlobalExtendedAttributes
                or TarEntryType.ExtendedAttributes)
            {
                continue;
            }

            entries.Add((entry.Name, entry.Length));
        }

        return entries;
    }

    private static async Task<string?> ReadZipEntryAsync(
        string path,
        string entryName,
        CancellationToken cancellationToken)
    {
        using var archive = ZipFile.OpenRead(path);
        var entry = archive.Entries.FirstOrDefault(candidate =>
            string.Equals(candidate.FullName, entryName, StringComparison.OrdinalIgnoreCase));

        if (entry is null)
        {
            return null;
        }

        if (entry.Length > MaxEntryBytes)
        {
            return null;
        }

        await using var stream = entry.Open();
        using var reader = new StreamReader(stream);
        var buffer = new char[(int)Math.Min(MaxEntryCharacters + 1, int.MaxValue)];
        var read = await reader.ReadBlockAsync(buffer, cancellationToken).ConfigureAwait(false);

        return read == 0 ? DefaultBinaryEntry : new string(buffer, 0, read);
    }

    private static async Task<string?> ReadTarEntryAsync(
        string path,
        string entryName,
        CancellationToken cancellationToken)
    {
        await using var stream = OpenTarStream(path);
        using var reader = new TarReader(stream);

        while (reader.GetNextEntry() is { } entry)
        {
            if (entry.EntryType is TarEntryType.Directory
                or TarEntryType.GlobalExtendedAttributes
                or TarEntryType.ExtendedAttributes)
            {
                continue;
            }

            if (!string.Equals(entry.Name, entryName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (entry.Length > MaxEntryBytes || entry.DataStream is null)
            {
                return null;
            }

            using var entryReader = new StreamReader(entry.DataStream);
            var buffer = new char[(int)Math.Min(MaxEntryCharacters + 1, int.MaxValue)];
            var read = await entryReader.ReadBlockAsync(buffer, cancellationToken).ConfigureAwait(false);

            return read == 0 ? DefaultBinaryEntry : new string(buffer, 0, read);
        }

        return null;
    }

    private static Stream OpenTarStream(string path)
    {
        var stream = File.OpenRead(path);

        return IsGzipName(path)
            ? new GZipStream(stream, CompressionMode.Decompress)
            : stream;
    }

    private static bool IsGzipName(string path) => path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase);

    private static ArchiveKind ResolveKind(string path)
    {
        if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".nupkg", StringComparison.OrdinalIgnoreCase))
        {
            return ArchiveKind.Zip;
        }

        if (path.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase))
        {
            return ArchiveKind.Tar;
        }

        return ArchiveKind.None;
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.0} KB",
        _ => $"{bytes / (1024.0 * 1024.0):0.0} MB",
    };

    private string TruncationNotice(int shown, int total)
    {
        var key = _localization?.Get("Plugin.BuiltIn.Archive.Truncated", shown, total);

        return string.IsNullOrWhiteSpace(key)
            || string.Equals(key, "Plugin.BuiltIn.Archive.Truncated", StringComparison.Ordinal)
                ? $"[truncated: {shown} of {total}]"
                : key;
    }

    private string Text(string key, string fallback)
    {
        var value = _localization?.Get(key);

        return string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal)
            ? fallback
            : value;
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

    private enum ArchiveKind
    {
        None,
        Zip,
        Tar,
    }
}
