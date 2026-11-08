using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Services;

namespace Example.Notes;

/// <summary>A note the user or the agent stored.</summary>
/// <param name="Id">Stable identifier used for deletion.</param>
/// <param name="Text">Content of the note.</param>
/// <param name="CreatedAt">Creation timestamp.</param>
public sealed record Note(Guid Id, string Text, DateTimeOffset CreatedAt);

/// <summary>
/// Persists notes below the data directory of the application.
/// </summary>
/// <remarks>
/// Notes are plain JSON, so the file stays readable and the plugin needs no database. The plugin
/// resolves the same default data directory the host uses; a custom
/// <c>AppSettings.DataDirectory</c> is not visible to plugin code.
/// </remarks>
public sealed class NotesStore
{
    private const string PluginFolderName = "example.notes";
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = true };

    private readonly string _filePath;

    /// <summary>Initializes a new instance of the <see cref="NotesStore"/> class using the default location.</summary>
    public NotesStore()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            AppSettingsService.AppFolderName,
            "plugin-data",
            PluginFolderName,
            "notes.json"))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="NotesStore"/> class using <paramref name="filePath"/>.</summary>
    /// <param name="filePath">Full path of the JSON file that holds the notes.</param>
    public NotesStore(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        _filePath = filePath;
    }

    /// <summary>Path of the file the notes are stored in.</summary>
    public string FilePath => _filePath;

    /// <summary>Reads all notes, newest first.</summary>
    /// <returns>The stored notes; an empty list when nothing was saved yet.</returns>
    public IReadOnlyList<Note> Load()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var notes = JsonSerializer.Deserialize<List<Note>>(json, SerializerOptions) ?? [];
            return [.. notes.OrderByDescending(note => note.CreatedAt)];
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            // A damaged file must not break the page; the caller shows an empty list instead.
            return [];
        }
    }

    /// <summary>Adds a note and returns it.</summary>
    /// <param name="text">Content of the note.</param>
    /// <returns>The stored note, or <see langword="null"/> when the text was empty.</returns>
    public Note? Add(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var note = new Note(Guid.NewGuid(), text.Trim(), DateTimeOffset.Now);
        var notes = Load().ToList();
        notes.Insert(0, note);
        Save(notes);

        return note;
    }

    /// <summary>Deletes a note.</summary>
    /// <param name="id">Identifier of the note.</param>
    /// <returns><see langword="true"/> when a note was removed.</returns>
    public bool Remove(Guid id)
    {
        var notes = Load().ToList();
        if (notes.RemoveAll(note => note.Id == id) == 0)
        {
            return false;
        }

        Save(notes);
        return true;
    }

    private void Save(IEnumerable<Note> notes)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(_filePath, JsonSerializer.Serialize(notes, SerializerOptions));
    }
}
