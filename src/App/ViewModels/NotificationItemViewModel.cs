using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One entry of the notification centre. A decision that is still open renders its options as
/// buttons; text is resolved on access so a language switch only needs a refresh.
/// </summary>
public sealed partial class NotificationItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly NotificationHistoryEntry _entry;
    private readonly Action<NotificationItemViewModel> _markRead;
    private readonly Action<NotificationItemViewModel, string> _answer;

    /// <param name="localization">Localization service.</param>
    /// <param name="entry">The recorded notification or decision.</param>
    /// <param name="markRead">Marks this entry as read.</param>
    /// <param name="answer">Stores the chosen option of an open decision.</param>
    public NotificationItemViewModel(
        ILocalizationService localization,
        NotificationHistoryEntry entry,
        Action<NotificationItemViewModel> markRead,
        Action<NotificationItemViewModel, string> answer)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(markRead);
        ArgumentNullException.ThrowIfNull(answer);

        _localization = localization;
        _entry = entry;
        _markRead = markRead;
        _answer = answer;

        Options = BuildOptions();
    }

    /// <summary>Gets the recorded entry behind the row.</summary>
    public NotificationHistoryEntry Entry => _entry;

    /// <summary>Gets the heading.</summary>
    public string Title => string.IsNullOrWhiteSpace(_entry.Title)
        ? _localization["Notifications.Untitled"]
        : _entry.Title;

    /// <summary>Gets the body text.</summary>
    public string Message => _entry.Message;

    /// <summary>Gets the local time of the entry.</summary>
    public string TimeText => _entry.CreatedAt.ToLocalTime().ToString("g");

    /// <summary>Gets the severity as a localized label.</summary>
    public string SeverityText => _localization[$"Notifications.Severity.{_entry.Severity}"];

    /// <summary>Gets the localized target of the "mark as read" action.</summary>
    public string MarkReadLabel => _localization["Notifications.MarkRead"];

    /// <summary>Gets the localized heading shown above the answer of a decided entry.</summary>
    public string AnswerLabel => _localization["Notifications.AnswerLabel"];

    /// <summary>Gets a value indicating whether the entry is a decision still waiting for an answer.</summary>
    public bool IsOpenDecision => _entry.IsOpenDecision;

    /// <summary>Gets a value indicating whether the entry has not been read yet.</summary>
    public bool IsUnread => !_entry.IsRead;

    /// <summary>Gets a value indicating whether the answer is known.</summary>
    public bool HasAnswer => _entry.Answer is { Length: > 0 };

    /// <summary>Gets the chosen answer, or an empty string.</summary>
    public string AnswerText => HasAnswer
        ? _localization.Get("Notifications.Answer", _entry.Answer!)
        : string.Empty;

    /// <summary>Gets the recorded source, or an empty string.</summary>
    public string SourceText => _entry.Source ?? string.Empty;

    /// <summary>Gets a value indicating whether a source is recorded.</summary>
    public bool HasSource => !string.IsNullOrWhiteSpace(_entry.Source);

    /// <summary>Gets the buttons of an open decision, in display order.</summary>
    public IReadOnlyList<NotificationOptionViewModel> Options { get; private set; } = [];

    /// <summary>Gets a value indicating whether the row shows option buttons.</summary>
    public bool HasOptions => Options.Count > 0;

    /// <summary>Marks the entry as read.</summary>
    [RelayCommand]
    private void MarkRead() => _markRead(this);

    /// <summary>Re-resolves the localized labels after a language switch.</summary>
    public void RefreshLocalizedText()
    {
        Options = BuildOptions();

        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(SeverityText));
        OnPropertyChanged(nameof(MarkReadLabel));
        OnPropertyChanged(nameof(AnswerLabel));
        OnPropertyChanged(nameof(AnswerText));
        OnPropertyChanged(nameof(Options));
        OnPropertyChanged(nameof(HasOptions));
    }

    private List<NotificationOptionViewModel> BuildOptions()
    {
        if (!_entry.IsOpenDecision)
        {
            return [];
        }

        var options = new List<NotificationOptionViewModel>(_entry.Options.Count);

        for (var index = 0; index < _entry.Options.Count; index++)
        {
            var id = _entry.Options[index];

            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            // Older files only hold identifiers, so those act as their own label.
            var text = index < _entry.OptionLabels.Count && !string.IsNullOrWhiteSpace(_entry.OptionLabels[index])
                ? _entry.OptionLabels[index]
                : id;

            options.Add(new NotificationOptionViewModel(
                id,
                text,
                option => _answer(this, option.Id)));
        }

        return options;
    }
}

/// <summary>One selectable answer of an open decision.</summary>
public sealed partial class NotificationOptionViewModel : ObservableObject
{
    private readonly Action<NotificationOptionViewModel> _choose;

    /// <summary>Initializes a new instance of the <see cref="NotificationOptionViewModel"/> class.</summary>
    /// <param name="id">Identifier stored in the history.</param>
    /// <param name="text">Localized button text.</param>
    /// <param name="choose">Callback that stores the answer.</param>
    public NotificationOptionViewModel(
        string id,
        string text,
        Action<NotificationOptionViewModel> choose)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(choose);

        Id = id;
        Text = text;
        _choose = choose;
    }

    /// <summary>Gets the identifier stored in the history.</summary>
    public string Id { get; }

    /// <summary>Gets the localized button text.</summary>
    public string Text { get; }

    /// <summary>Stores this option as the answer.</summary>
    [RelayCommand]
    private void Choose() => _choose(this);
}
