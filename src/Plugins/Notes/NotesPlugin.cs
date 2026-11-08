using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.Globalization;
using System.Text;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Example.Notes.ViewModels;
using Microsoft.SemanticKernel;

namespace Example.Notes;

/// <summary>
/// Example plugin that stores notes on disk, shows them on a page and lets the agent read them.
/// </summary>
/// <remarks>
/// The plugin declares <see cref="PluginPermission.FileSystem"/>. The host refuses to activate it
/// until the user granted that permission, so the store below can assume it may write a file.
/// </remarks>
[Export(typeof(IAgentWorkspacePlugin))]
[Export(typeof(IAgentPlugin))]
[Export(typeof(IUiPlugin))]
[Export(typeof(IPluginPermissions))]
public sealed class NotesPlugin : IAgentPlugin, IUiPlugin, IPluginPermissions
{
    private readonly NotesStore _store = new();
    private readonly IReadOnlyList<PluginViewContribution> _pages;

    /// <summary>Initializes a new instance of the <see cref="NotesPlugin"/> class.</summary>
    public NotesPlugin()
    {
        _pages =
        [
            new PluginViewContribution("example.notes.page", typeof(NotesViewModel))
            {
                Title = Localization.Get("Plugins.Example.Notes.Title", "Notes"),
                IconKey = "NotebookOutline",
                Description = Localization.Get(
                    "Plugins.Example.Notes.PageDescription",
                    "Keeps short notes on disk and hands them to the agent."),
                SortOrder = 510,
                ViewModelFactory = () => new NotesViewModel(_store),
            },
        ];
    }

    /// <inheritdoc />
    public string Id => "example.notes";

    /// <inheritdoc />
    public string Name => Localization.Get("Plugins.Example.Notes.Name", "Notes");

    /// <inheritdoc />
    public string? Version => typeof(NotesPlugin).Assembly.GetName().Version?.ToString(3);

    /// <inheritdoc />
    public string? Author => "Avalonia Agent Workspace";

    /// <inheritdoc />
    public string? Description => Localization.Get(
        "Plugins.Example.Notes.Description",
        "Stores notes in the application data folder and makes them available to the agent.");

    /// <inheritdoc />
    public object AgentFunctions => this;

    /// <inheritdoc />
    public IReadOnlyList<PluginViewContribution> Views => _pages;

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.FileSystem;

    /// <summary>Lists the stored notes.</summary>
    [KernelFunction("list_notes")]
    [Description("Lists the notes the user stored, newest first.")]
    public string ListNotes()
    {
        var notes = _store.Load();
        if (notes.Count == 0)
        {
            return "No notes stored.";
        }

        var builder = new StringBuilder();
        foreach (var note in notes)
        {
            builder.AppendLine(
                string.Format(
                    CultureInfo.InvariantCulture,
                    "- [{0}] {1} ({2:yyyy-MM-dd HH:mm})",
                    note.Id,
                    note.Text,
                    note.CreatedAt));
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Adds a note.</summary>
    /// <param name="text">Content of the note.</param>
    [KernelFunction("add_note")]
    [Description("Stores a new note with the given text.")]
    public string AddNote(string text)
    {
        var note = _store.Add(text);
        return note is null
            ? "The note was empty and was not stored."
            : $"Stored note {note.Id}.";
    }

    /// <summary>Deletes a note by its identifier.</summary>
    /// <param name="id">Identifier shown by <c>list_notes</c>.</param>
    [KernelFunction("delete_note")]
    [Description("Deletes a stored note by its identifier.")]
    public string DeleteNote(string id)
    {
        if (!Guid.TryParse(id, out var noteId))
        {
            return "The identifier is not a valid note id.";
        }

        return _store.Remove(noteId) ? "Note deleted." : "No note with that identifier exists.";
    }
}
