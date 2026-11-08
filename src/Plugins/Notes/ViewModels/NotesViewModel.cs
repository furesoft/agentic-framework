using System;
using System.Collections.ObjectModel;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Example.Notes.ViewModels;

/// <summary>
/// Drives the notes page the plugin contributes.
/// </summary>
public sealed partial class NotesViewModel : ObservableObject
{
    private readonly ILocalizationService? _localization;
    private readonly NotesStore _store;
    private string _newNote = string.Empty;
    private string _status = string.Empty;
    private Note? _selectedNote;

    /// <summary>Initializes a new instance of the <see cref="NotesViewModel"/> class.</summary>
    /// <param name="store">Store the notes are read from and written to.</param>
    public NotesViewModel(NotesStore store)
    {
        ArgumentNullException.ThrowIfNull(store);

        _store = store;
        _localization = LocalizationLocator.Current;

        if (_localization is not null)
        {
            _localization.CultureChanged += OnCultureChanged;
        }

        Reload();
    }

    /// <summary>Notes currently stored.</summary>
    public ObservableCollection<Note> Notes { get; } = [];

    /// <summary>Text of the note that is about to be added.</summary>
    public string NewNote
    {
        get => _newNote;
        set => SetProperty(ref _newNote, value);
    }

    /// <summary>Note selected in the list; the target of the delete command.</summary>
    public Note? SelectedNote
    {
        get => _selectedNote;
        set => SetProperty(ref _selectedNote, value);
    }

    /// <summary>Status message of the last action.</summary>
    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    /// <summary><see langword="true"/> while no note is stored.</summary>
    public bool HasNoNotes => Notes.Count == 0;

    /// <summary>Localized label of the input box.</summary>
    public string NewNoteLabel => Localization.Get("Plugins.Example.Notes.NewNoteLabel", "New note");

    /// <summary>Localized caption of the add button.</summary>
    public string AddLabel => Localization.Get("Plugins.Example.Notes.Add", "Add note");

    /// <summary>Localized caption of the delete button.</summary>
    public string DeleteLabel => Localization.Get("Plugins.Example.Notes.Delete", "Delete");

    /// <summary>Localized caption of the list.</summary>
    public string ListLabel => Localization.Get("Plugins.Example.Notes.ListLabel", "Stored notes");

    /// <summary>Localized text shown when no note exists.</summary>
    public string EmptyLabel => Localization.Get("Plugins.Example.Notes.Empty", "No notes stored yet.");

    /// <summary>Localized hint that names the storage location.</summary>
    public string StorageHint => string.Format(
        System.Globalization.CultureInfo.CurrentCulture,
        Localization.Get("Plugins.Example.Notes.StorageHint", "Stored in {0}"),
        _store.FilePath);

    /// <summary>Stores the text of <see cref="NewNote"/>.</summary>
    [RelayCommand]
    private void Add()
    {
        if (_store.Add(NewNote) is null)
        {
            Status = Localization.Get("Plugins.Example.Notes.EmptyText", "Please enter a note first.");
            return;
        }

        NewNote = string.Empty;
        Status = string.Empty;
        Reload();
    }

    /// <summary>Deletes the selected note.</summary>
    [RelayCommand]
    private void Delete()
    {
        if (SelectedNote is null)
        {
            return;
        }

        Status = _store.Remove(SelectedNote.Id)
            ? string.Empty
            : Localization.Get("Plugins.Example.Notes.DeleteFailed", "The note could not be deleted.");

        Reload();
    }

    private void Reload()
    {
        Notes.Clear();
        foreach (var note in _store.Load())
        {
            Notes.Add(note);
        }

        SelectedNote = null;
        OnPropertyChanged(nameof(HasNoNotes));
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        OnPropertyChanged(nameof(NewNoteLabel));
        OnPropertyChanged(nameof(AddLabel));
        OnPropertyChanged(nameof(DeleteLabel));
        OnPropertyChanged(nameof(ListLabel));
        OnPropertyChanged(nameof(EmptyLabel));
        OnPropertyChanged(nameof(StorageHint));
    }
}
