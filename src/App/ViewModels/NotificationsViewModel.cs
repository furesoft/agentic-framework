using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Notification centre page: shows what was shown before, lets the user filter to unread entries and
/// answer decisions that are still open. Every change goes through
/// <see cref="INotificationHistoryService"/>, so the tray menu stays in sync.
/// </summary>
public sealed partial class NotificationsViewModel : ViewModelBase
{
    private readonly INotificationHistoryService _history;
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private readonly EventHandler _historyChangedHandler;

    private bool _showUnreadOnly;

    /// <summary>Initializes a new instance of the <see cref="NotificationsViewModel"/> class.</summary>
    /// <param name="history">Persistent list of notifications and decisions.</param>
    /// <param name="localization">Localization service.</param>
    public NotificationsViewModel(
        INotificationHistoryService history,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(localization);

        _history = history;
        _localization = localization;
        _cultureHandler = OnCultureChanged;
        _historyChangedHandler = OnHistoryChanged;

        _localization.CultureChanged += _cultureHandler;
        _history.Changed += _historyChangedHandler;

        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasItems));

        Reload();
    }

    /// <summary>Gets the visible entries, newest first.</summary>
    public ObservableCollection<NotificationItemViewModel> Items { get; } = [];

    /// <summary>Gets a value indicating whether any entry is visible.</summary>
    public bool HasItems => Items.Count > 0;

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["Notifications.Title"];

    /// <summary>Gets the localized page description.</summary>
    public string Description => _localization["Notifications.Description"];

    /// <summary>Gets the localized heading of the list.</summary>
    public string ListHeading => _localization["Notifications.ListHeading"];

    /// <summary>Gets the localized empty state for the active filter.</summary>
    public string EmptyState => ShowUnreadOnly
        ? _localization["Notifications.Empty.Unread"]
        : _localization["Notifications.Empty"];

    /// <summary>Gets the localized label of the unread filter.</summary>
    public string UnreadOnlyLabel => _localization["Notifications.UnreadOnly"];

    /// <summary>Gets the localized label of the "mark all read" action.</summary>
    public string MarkAllReadLabel => _localization["Notifications.MarkAllRead"];

    /// <summary>Gets the localized label of the "clear" action.</summary>
    public string ClearLabel => _localization["Notifications.Clear"];

    /// <summary>Gets the localized summary of the remaining entries.</summary>
    public string CountText => _localization.Get("Notifications.Count", Items.Count);

    /// <summary>Gets the localized number of unread entries.</summary>
    public string UnreadCountText => _localization.Get("Notifications.UnreadCount", _history.UnreadCount);

    /// <summary>Gets a value indicating whether any entry is unread.</summary>
    public bool HasUnread => _history.UnreadCount > 0;

    /// <summary>Gets a value indicating whether any entry is recorded.</summary>
    public bool HasEntries => Items.Count > 0 || _history.Entries.Count > 0;

    /// <summary>Gets or sets a value indicating whether only unread entries are listed.</summary>
    public bool ShowUnreadOnly
    {
        get => _showUnreadOnly;
        set
        {
            if (!SetProperty(ref _showUnreadOnly, value))
            {
                return;
            }

            Reload();
        }
    }

    /// <summary>Marks every entry as read.</summary>
    [RelayCommand]
    private void MarkAllRead() => _history.MarkAllRead();

    /// <summary>Deletes the whole history.</summary>
    [RelayCommand]
    private void Clear() => _history.Clear();

    private void OnHistoryChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            Reload();
            return;
        }

        Dispatcher.UIThread.Post(Reload);
    }

    private void Reload()
    {
        var stored = _history.Entries
            .Where(entry => !_showUnreadOnly || !entry.IsRead)
            .ToList();

        Items.Clear();

        foreach (var entry in stored)
        {
            Items.Add(new NotificationItemViewModel(
                _localization,
                entry,
                MarkRead,
                Answer));
        }

        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(HasEntries));
        OnPropertyChanged(nameof(HasUnread));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(UnreadCountText));
        OnPropertyChanged(nameof(EmptyState));
    }

    private void MarkRead(NotificationItemViewModel item) => _history.MarkRead(item.Entry.Id);

    private void Answer(NotificationItemViewModel item, string optionId)
        => _history.SetAnswer(item.Entry.Id, optionId);

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e) => RefreshLocalizedText();

    private void RefreshLocalizedText()
    {
        foreach (var item in Items)
        {
            item.RefreshLocalizedText();
        }

        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(ListHeading));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(UnreadOnlyLabel));
        OnPropertyChanged(nameof(MarkAllReadLabel));
        OnPropertyChanged(nameof(ClearLabel));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(UnreadCountText));
    }
}
