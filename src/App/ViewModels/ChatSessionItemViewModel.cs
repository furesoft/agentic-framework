using System;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Entry of the session list. Wraps the persistable <see cref="ChatSession"/> because the plain
/// model carries no change notification, which the list needs for renaming and for highlighting
/// the active conversation.
/// </summary>
public sealed partial class ChatSessionItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly Action<ChatSessionItemViewModel> _activate;
    private readonly Action<ChatSessionItemViewModel> _delete;
    private readonly Action<ChatSession, string> _rename;

    /// <summary>Initializes a new instance of the <see cref="ChatSessionItemViewModel"/> class.</summary>
    /// <param name="session">The persisted conversation behind the entry.</param>
    /// <param name="localization">Localization service for the entry texts.</param>
    /// <param name="activate">Called when the user selects the entry.</param>
    /// <param name="delete">Called when the user removes the conversation.</param>
    /// <param name="rename">Called when the user keeps an edited title.</param>
    public ChatSessionItemViewModel(
        ChatSession session,
        ILocalizationService localization,
        Action<ChatSessionItemViewModel> activate,
        Action<ChatSessionItemViewModel> delete,
        Action<ChatSession, string> rename)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(activate);
        ArgumentNullException.ThrowIfNull(delete);
        ArgumentNullException.ThrowIfNull(rename);

        Session = session;
        _localization = localization;
        _activate = activate;
        _delete = delete;
        _rename = rename;
    }

    /// <summary>Gets the persisted conversation behind the entry.</summary>
    public ChatSession Session { get; }

    /// <summary>Gets the title; a conversation whose title is still empty shows a placeholder.</summary>
    public string Title => string.IsNullOrWhiteSpace(Session.Title)
        ? _localization["Chat.Session.Untitled"]
        : Session.Title;

    /// <summary>Gets the last change of the conversation, formatted with the current culture.</summary>
    public string Timestamp => Session.UpdatedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);

    /// <summary>Gets or sets the title being edited.</summary>
    [ObservableProperty]
    private string _editTitle = string.Empty;

    /// <summary>Gets or sets a value indicating whether the title is being edited.</summary>
    [ObservableProperty]
    private bool _isEditing;

    /// <summary>Gets or sets a value indicating whether this conversation is the active one.</summary>
    [ObservableProperty]
    private bool _isActive;

    /// <summary>Gets the localized tooltip of the rename button.</summary>
    public string RenameTooltip => _localization["Chat.Session.Rename"];

    /// <summary>Gets the localized tooltip of the delete button.</summary>
    public string DeleteTooltip => _localization["Chat.Session.Delete"];

    /// <summary>Raises change notifications for the derived text after an external change.</summary>
    public void RefreshDerivedText()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Timestamp));
        OnPropertyChanged(nameof(RenameTooltip));
        OnPropertyChanged(nameof(DeleteTooltip));
    }

    /// <summary>Activates the conversation.</summary>
    [RelayCommand]
    private void Activate() => _activate(this);

    /// <summary>Starts editing the title.</summary>
    [RelayCommand]
    private void BeginRename()
    {
        EditTitle = Session.Title;
        IsEditing = true;
    }

    /// <summary>Keeps the edited title.</summary>
    [RelayCommand]
    private void ConfirmRename()
    {
        _rename(Session, EditTitle);
        EditTitle = string.Empty;
        IsEditing = false;
        OnPropertyChanged(nameof(Title));
    }

    /// <summary>Discards the edited title.</summary>
    [RelayCommand]
    private void CancelRename()
    {
        EditTitle = string.Empty;
        IsEditing = false;
    }

    /// <summary>Removes the conversation.</summary>
    [RelayCommand]
    private void Delete() => _delete(this);
}
