using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Developer page that shows every recorded tool call with the arguments it received and the result
/// it returned.
/// </summary>
/// <remarks>
/// The log lives in memory and is written by the kernel's invocation filter, so this page only reads
/// a snapshot. Refresh happens on the log's change event instead of a timer: a call is only worth
/// showing once it happened, and a poll would either lag behind or burn cycles on an idle app.
/// </remarks>
public sealed partial class ToolInspectorViewModel : ViewModelBase
{
    private readonly IToolCallLog _log;
    private readonly ILocalizationService _localization;
    private readonly IUiThreadDispatcher? _dispatcher;
    private readonly EventHandler _logChangedHandler;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    [ObservableProperty]
    private string _filter = string.Empty;

    [ObservableProperty]
    private bool _showOnlyFailures;

    /// <summary>Initializes a new instance of the <see cref="ToolInspectorViewModel"/> class.</summary>
    /// <param name="log">Store that keeps the recorded calls.</param>
    /// <param name="localization">Localization service.</param>
    /// <param name="dispatcher">
    /// Optional marshaller. The log is filled from a provider callback, which may arrive on a
    /// background thread, and the page collection may only change on the UI thread.
    /// </param>
    public ToolInspectorViewModel(
        IToolCallLog log,
        ILocalizationService localization,
        IUiThreadDispatcher? dispatcher = null)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(localization);

        _log = log;
        _localization = localization;
        _dispatcher = dispatcher;
        _logChangedHandler = (_, _) => Refresh();
        _cultureHandler = (_, _) => Refresh();

        Entries.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasEntries));
            OnPropertyChanged(nameof(CountText));
        };

        _log.EntriesChanged += _logChangedHandler;
        _localization.CultureChanged += _cultureHandler;

        Refresh();
    }

    /// <summary>Gets the calls that match the current filter, newest first.</summary>
    public ObservableCollection<ToolInspectorItemViewModel> Entries { get; } = [];

    /// <summary>Gets a value indicating whether anything is shown.</summary>
    public bool HasEntries => Entries.Count > 0;

    /// <summary>Gets the page heading.</summary>
    public string Title => _localization["DevTools.Title"];

    /// <summary>Gets the line under the heading.</summary>
    public string Description => _localization["DevTools.Description"];

    /// <summary>Gets the heading of the call list.</summary>
    public string ListHeading => _localization["DevTools.ListHeading"];

    /// <summary>Gets the label of the filter box.</summary>
    public string FilterLabel => _localization["DevTools.FilterLabel"];

    /// <summary>Gets the label of the failure filter.</summary>
    public string ShowOnlyFailuresLabel => _localization["DevTools.ShowOnlyFailures"];

    /// <summary>Gets the label of the clear button.</summary>
    public string ClearLabel => _localization["DevTools.Clear"];

    /// <summary>Gets the label of the arguments block.</summary>
    public string ArgumentsLabel => _localization["DevTools.Arguments"];

    /// <summary>Gets the label of the result block.</summary>
    public string ResultLabel => _localization["DevTools.Result"];

    /// <summary>Gets the text shown when no call was recorded.</summary>
    public string EmptyState => _localization["DevTools.Empty"];

    /// <summary>Gets the text shown when the filter hides everything.</summary>
    public string NoMatchState => _localization["DevTools.NoMatch"];

    /// <summary>Gets the number of shown calls.</summary>
    public string CountText => _localization.Get("DevTools.Count", Entries.Count, _log.MaxEntries);

    /// <summary>Gets a value indicating whether the log is empty, so the empty state may show.</summary>
    public bool ShowEmptyState => !HasEntries && _log.Snapshot().Count == 0;

    /// <summary>Gets a value indicating whether the filter hides every entry.</summary>
    public bool ShowNoMatchState => !HasEntries && _log.Snapshot().Count > 0;

    partial void OnFilterChanged(string value) => Refresh();

    partial void OnShowOnlyFailuresChanged(bool value) => Refresh();

    /// <summary>Forgets every recorded call.</summary>
    [RelayCommand]
    private void Clear()
    {
        _log.Clear();
        Refresh();
    }

    /// <summary>Reloads the list from the log and re-applies the filter.</summary>
    private void Refresh()
    {
        if (_dispatcher is not null)
        {
            // The log raises its event from the invoking thread; the collection belongs to the UI.
            _ = _dispatcher.InvokeAsync(() =>
            {
                RefreshCore();
                return Task.CompletedTask;
            });

            return;
        }

        RefreshCore();
    }

    /// <summary>Rebuilds <see cref="Entries"/>; must run on the UI thread.</summary>
    private void RefreshCore()
    {
        var query = _log.Snapshot().AsEnumerable();

        if (ShowOnlyFailures)
        {
            query = query.Where(entry => entry.State == ToolActivityState.Failed);
        }

        if (!string.IsNullOrWhiteSpace(Filter))
        {
            var term = Filter.Trim();

            query = query.Where(entry =>
                entry.FunctionName.Contains(term, StringComparison.OrdinalIgnoreCase)
                || entry.Arguments.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (entry.Result?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        // Newest first: the call the user just triggered is the one they want to read.
        var items = query
            .OrderByDescending(entry => entry.Timestamp)
            .Select(entry => new ToolInspectorItemViewModel(entry, _localization))
            .ToList();

        Entries.Clear();

        foreach (var item in items)
        {
            Entries.Add(item);
        }

        NotifyAll();
    }

    /// <summary>Raises the changes for the computed labels after a reload or a language switch.</summary>
    private void NotifyAll()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(ListHeading));
        OnPropertyChanged(nameof(FilterLabel));
        OnPropertyChanged(nameof(ShowOnlyFailuresLabel));
        OnPropertyChanged(nameof(ClearLabel));
        OnPropertyChanged(nameof(ArgumentsLabel));
        OnPropertyChanged(nameof(ResultLabel));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(NoMatchState));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(ShowEmptyState));
        OnPropertyChanged(nameof(ShowNoMatchState));
        OnPropertyChanged(nameof(HasEntries));
    }
}
