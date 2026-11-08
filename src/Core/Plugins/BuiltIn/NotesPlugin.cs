using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Small persistent memory for facts the user wants an agent to keep: preferences, server names,
/// "always answer in formal German". Survives a restart because it is stored as JSON.
/// </summary>
/// <remarks>
/// The notes live in a single JSON file. Writes are serialized and atomic (temporary file plus
/// move), so a crash cannot leave a half written store behind. There is deliberately no
/// <c>forget</c> function: an agent must not silently drop what the user told it. The store is
/// capped so it can never grow into the context window without a topic being asked for.
/// </remarks>
public sealed class NotesPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Notes";

    /// <summary>Maximum number of entries returned without a topic.</summary>
    public const int MaxRecentEntries = 10;

    /// <summary>Maximum length of one note handed to the model.</summary>
    public const int MaxNoteCharacters = 400;

    /// <summary>Maximum length of a note accepted for storage.</summary>
    public const int MaxStoredCharacters = 4_000;

    private const string DefaultEmpty = "No notes are stored yet.";
    private const string DefaultCorrupt = "The note file could not be read and was left untouched.";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly string _filePath;
    private readonly ILocalizationService? _localization;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Initializes a new instance of the <see cref="NotesPlugin"/> class.</summary>
    /// <param name="filePath">Full path of the JSON note file.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public NotesPlugin(string filePath, ILocalizationService? localization = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        _filePath = Path.GetFullPath(filePath);
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.FileSystem;

    /// <summary>Stores a note under a topic.</summary>
    /// <param name="topic">Short topic, used as the search key.</param>
    /// <param name="text">The fact to remember.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A localized confirmation.</returns>
    [KernelFunction("remember")]
    [Description("Stores a short fact, preference or instruction under a topic so it is available in later conversations. Use it when the user says 'remember that ...' or states a lasting preference.")]
    public async Task<string> RememberAsync(
        [Description("Short topic, e.g. 'coding-style' or 'server'.")] string topic,
        [Description("The fact to remember.")] string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(topic);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var entry = new NoteEntry(
            topic.Trim(),
            Trim(text.Trim(), MaxStoredCharacters),
            DateTimeOffset.UtcNow);

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var notes = await ReadAsync(cancellationToken).ConfigureAwait(false) ?? [];
            notes.RemoveAll(existing => string.Equals(
                existing.Topic,
                entry.Topic,
                StringComparison.OrdinalIgnoreCase));
            notes.Add(entry);

            await WriteAsync(notes, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        return _localization?.Get("Plugin.BuiltIn.Notes.Saved", entry.Topic)
            ?? $"Note stored under '{entry.Topic}'.";
    }

    /// <summary>Reads the stored notes, optionally filtered by topic.</summary>
    /// <param name="topic">Optional topic prefix; empty returns the most recent notes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The matching notes with topic and timestamp, newest first.</returns>
    [KernelFunction("recall")]
    [Description("Reads stored notes. Pass a topic to get everything stored under it, or omit it to get the most recent notes. Use it at the start of a conversation when the user refers to earlier instructions.")]
    public async Task<string> RecallAsync(
        [Description("Optional topic or topic prefix.")] string? topic = null,
        CancellationToken cancellationToken = default)
    {
        List<NoteEntry>? notes;

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            notes = await ReadAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        if (notes is null)
        {
            return _localization?[GetKey("Corrupt")] ?? DefaultCorrupt;
        }

        if (notes.Count == 0)
        {
            return _localization?[GetKey("Empty")] ?? DefaultEmpty;
        }

        var query = topic?.Trim();

        var selected = string.IsNullOrEmpty(query)
            ? notes.OrderByDescending(static entry => entry.CreatedAt).Take(MaxRecentEntries).ToList()
            : notes
                .Where(entry => entry.Topic.StartsWith(query, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(static entry => entry.CreatedAt)
                .Take(MaxRecentEntries)
                .ToList();

        if (selected.Count == 0)
        {
            return _localization?.Get("Plugin.BuiltIn.Notes.NoMatch", query!)
                ?? $"No notes stored under '{query}'.";
        }

        var lines = selected.Select(entry =>
        {
            var text = Trim(entry.Text, MaxNoteCharacters);
            var truncated = text.Length != entry.Text.Length;
            var suffix = truncated
                ? " … " + (_localization?.Get("Plugin.BuiltIn.Notes.Truncated", MaxNoteCharacters)
                    ?? $"(shortened to {MaxNoteCharacters} characters)")
                : string.Empty;

            return $"[{entry.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}] {entry.Topic}: {text}{suffix}";
        });

        return string.Join(Environment.NewLine, lines);
    }

    private async Task<List<NoteEntry>?> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            await using var stream = File.OpenRead(_filePath);
            return await JsonSerializer
                .DeserializeAsync<List<NoteEntry>>(stream, SerializerOptions, cancellationToken)
                .ConfigureAwait(false)
                ?? [];
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private async Task WriteAsync(List<NoteEntry> notes, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath);

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporary = _filePath + ".tmp";

        await using (var stream = File.Create(temporary))
        {
            await JsonSerializer
                .SerializeAsync(stream, notes, SerializerOptions, cancellationToken)
                .ConfigureAwait(false);
        }

        File.Move(temporary, _filePath, overwrite: true);
    }

    private static string Trim(string value, int limit)
        => value.Length <= limit ? value : value[..limit];

    private static string GetKey(string suffix) => $"Plugin.BuiltIn.Notes.{suffix}";

    /// <summary>One stored note.</summary>
    /// <param name="Topic">Topic the note was stored under.</param>
    /// <param name="Text">The remembered text.</param>
    /// <param name="CreatedAt">Creation time in UTC.</param>
    public sealed record NoteEntry(string Topic, string Text, DateTimeOffset CreatedAt);
}
