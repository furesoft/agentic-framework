using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Usage analytics page: how many tokens were used and what they cost in a period, split by agent
/// and by model.
/// </summary>
/// <remarks>
/// The page adds no accounting of its own. It asks the tested core aggregation
/// (<see cref="CostReportBuilder"/>) for a report over the stored log and only formats the result,
/// so the dashboard, the tool and the export can never disagree about a number. Prices come from
/// the model database; a request whose price is unknown stays visible as unknown instead of turning
/// into a zero, and a local model counts as "no cost information" rather than as free.
/// </remarks>
public sealed partial class CostDashboardViewModel : ViewModelBase, IDisposable
{
    private readonly IUsageLog _log;
    private readonly IModelMetadataSource? _metadata;
    private readonly ILocalizationService _localization;
    private readonly IUiThreadDispatcher? _dispatcher;
    private readonly TimeProvider _timeProvider;
    private readonly EventHandler _logChangedHandler;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    private bool _disposed;

    /// <summary>Currently selected period; the report is rebuilt whenever it changes.</summary>
    [ObservableProperty]
    private UsagePeriodOption? _selectedPeriod;

    /// <summary>Initializes a new instance of the <see cref="CostDashboardViewModel"/> class.</summary>
    /// <param name="log">Stored usage entries.</param>
    /// <param name="metadata">Source of the reference prices; optional.</param>
    /// <param name="localization">Localization service.</param>
    /// <param name="dispatcher">
    /// Optional marshaller. Entries are recorded from a request callback that may run on a
    /// background thread, while the bound collections belong to the UI thread.
    /// </param>
    /// <param name="timeProvider">Clock used for the period boundaries; defaults to the system clock.</param>
    public CostDashboardViewModel(
        IUsageLog log,
        IModelMetadataSource? metadata,
        ILocalizationService localization,
        IUiThreadDispatcher? dispatcher = null,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(localization);

        _log = log;
        _metadata = metadata;
        _localization = localization;
        _dispatcher = dispatcher;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _logChangedHandler = (_, _) => Refresh();
        _cultureHandler = (_, _) => Refresh();

        _log.Changed += _logChangedHandler;
        _localization.CultureChanged += _cultureHandler;

        RebuildPeriods(UsagePeriod.Today);
        Refresh();
    }

    /// <summary>Gets the selectable periods.</summary>
    public ObservableCollection<UsagePeriodOption> Periods { get; } = [];

    /// <summary>Gets the sums per agent, highest token count first.</summary>
    public ObservableCollection<CostDashboardGroupViewModel> ByAgent { get; } = [];

    /// <summary>Gets the sums per model, highest token count first.</summary>
    public ObservableCollection<CostDashboardGroupViewModel> ByModel { get; } = [];

    /// <summary>Gets the report the page currently shows, or <see langword="null"/> before the first load.</summary>
    public CostReport? Report { get; private set; }

    /// <summary>Gets the page heading.</summary>
    public string Title => _localization["CostDashboard.Title"];

    /// <summary>Gets the line under the heading.</summary>
    public string Description => _localization["CostDashboard.Description"];

    /// <summary>Gets the label of the period selector.</summary>
    public string PeriodLabel => _localization["CostDashboard.Period"];

    /// <summary>Gets the heading of the totals block.</summary>
    public string TotalsHeading => _localization["CostDashboard.Totals"];

    /// <summary>Gets the label of the request total.</summary>
    public string RequestsLabel => _localization["CostDashboard.Requests"];

    /// <summary>Gets the label of the token total.</summary>
    public string TokensLabel => _localization["CostDashboard.Tokens"];

    /// <summary>Gets the label of the cost total.</summary>
    public string CostLabel => _localization["CostDashboard.Cost"];

    /// <summary>Gets the heading of the per-agent list.</summary>
    public string ByAgentHeading => _localization["CostDashboard.ByAgent"];

    /// <summary>Gets the heading of the per-model list.</summary>
    public string ByModelHeading => _localization["CostDashboard.ByModel"];

    /// <summary>Gets the text shown while the period holds no request.</summary>
    public string EmptyState => _localization["CostDashboard.Empty"];

    /// <summary>Gets the formatted number of requests in the period.</summary>
    public string RequestsText => FormatCount(Report?.Requests ?? 0);

    /// <summary>Gets the formatted total tokens of the period.</summary>
    public string TokensText => FormatCount(Report?.TotalTokens ?? 0);

    /// <summary>Gets the formatted prompt and completion tokens of the period.</summary>
    public string TokensBreakdownText => _localization.Get(
        "CostDashboard.TokensBreakdown",
        FormatCount(Report?.PromptTokens ?? 0),
        FormatCount(Report?.CompletionTokens ?? 0));

    /// <summary>Gets the formatted estimated cost of the period.</summary>
    public string CostText
    {
        get
        {
            if (Report is null || Report.IsEmpty)
            {
                return FormatCount(0);
            }

            if (Report.IsLocalOnly)
            {
                return _localization["CostReport.LocalCost"];
            }

            if (Report.EstimatedCost <= 0m)
            {
                return _localization["CostDashboard.CostUnknown"];
            }

            var money = Report.EstimatedCost.ToString("0.#####", CultureInfo.CurrentCulture);

            return Report.HasUnknownCost ? money + " *" : money;
        }
    }

    /// <summary>Gets the number of logged requests against the log's capacity.</summary>
    public string CountText => _localization.Get(
        "CostDashboard.Count",
        FormatCount(_log.Snapshot().Count),
        FormatCount(_log.MaxEntries));

    /// <summary>Gets the note about requests whose price is unknown, or an empty string.</summary>
    public string UnknownCostNote => Report is { } report && report.HasUnknownCost
        ? _localization.Get("CostDashboard.UnknownNote", FormatCount(report.UnknownCostRequests))
        : string.Empty;

    /// <summary>Gets the note about requests answered by a local model, or an empty string.</summary>
    public string LocalNote => Report is { } report && report.LocalRequests > 0
        ? _localization.Get("CostDashboard.LocalNote", FormatCount(report.LocalRequests))
        : string.Empty;

    /// <summary>Gets a value indicating whether the unknown-price note is shown.</summary>
    public bool HasUnknownCostNote => Report?.HasUnknownCost == true;

    /// <summary>Gets a value indicating whether the local-model note is shown.</summary>
    public bool HasLocalNote => Report?.LocalRequests > 0;

    /// <summary>Gets a value indicating whether the period holds at least one request.</summary>
    public bool HasEntries => Report?.IsEmpty == false;

    /// <summary>Gets a value indicating whether the empty state is shown.</summary>
    public bool ShowEmptyState => !HasEntries;

    /// <summary>Gets a value indicating whether the per-agent list is shown.</summary>
    public bool HasAgents => ByAgent.Count > 0;

    /// <summary>Gets a value indicating whether the per-model list is shown.</summary>
    public bool HasModels => ByModel.Count > 0;

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _log.Changed -= _logChangedHandler;
        _localization.CultureChanged -= _cultureHandler;
    }

    partial void OnSelectedPeriodChanged(UsagePeriodOption? value) => Refresh();

    /// <summary>Rebuilds the report from the stored entries.</summary>
    private void Refresh()
    {
        if (_dispatcher is not null)
        {
            // The log raises its event from the answering thread; the collections belong to the UI.
            _ = _dispatcher.InvokeAsync(() =>
            {
                RefreshCore();
                return Task.CompletedTask;
            });

            return;
        }

        RefreshCore();
    }

    /// <summary>Rebuilds the report and the bound lists; must run on the UI thread.</summary>
    private void RefreshCore()
    {
        var period = SelectedPeriod?.Period ?? UsagePeriod.Today;

        Report = CostReportBuilder.Build(
            _log.Snapshot(),
            period,
            _timeProvider.GetLocalNow(),
            modelId => _metadata?.Find(modelId)?.Pricing);

        Fill(ByAgent, Report.ByAgent, isAgent: true);
        Fill(ByModel, Report.ByModel, isAgent: false);

        NotifyAll();
    }

    private void Fill(
        ObservableCollection<CostDashboardGroupViewModel> target,
        IReadOnlyList<CostReportGroup> groups,
        bool isAgent)
    {
        var maxTokens = groups.Count == 0 ? 0 : groups.Max(static group => group.TotalTokens);

        target.Clear();

        foreach (var group in groups)
        {
            target.Add(new CostDashboardGroupViewModel(group, maxTokens, isAgent, _localization));
        }
    }

    /// <summary>Rebuilds the period labels and keeps the current selection.</summary>
    private void RebuildPeriods(UsagePeriod selected)
    {
        Periods.Clear();

        foreach (var period in Enum.GetValues<UsagePeriod>())
        {
            // The names live next to the report's period names so tool and dashboard agree.
            Periods.Add(new UsagePeriodOption(period, _localization["CostReport.PeriodName." + period]));
        }

        SelectedPeriod = Periods.FirstOrDefault(option => option.Period == selected) ?? Periods[0];
    }

    /// <summary>Raises the changes for the computed labels after a reload or a language switch.</summary>
    private void NotifyAll()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(PeriodLabel));
        OnPropertyChanged(nameof(TotalsHeading));
        OnPropertyChanged(nameof(RequestsLabel));
        OnPropertyChanged(nameof(TokensLabel));
        OnPropertyChanged(nameof(CostLabel));
        OnPropertyChanged(nameof(ByAgentHeading));
        OnPropertyChanged(nameof(ByModelHeading));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(RequestsText));
        OnPropertyChanged(nameof(TokensText));
        OnPropertyChanged(nameof(TokensBreakdownText));
        OnPropertyChanged(nameof(CostText));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(UnknownCostNote));
        OnPropertyChanged(nameof(LocalNote));
        OnPropertyChanged(nameof(HasUnknownCostNote));
        OnPropertyChanged(nameof(HasLocalNote));
        OnPropertyChanged(nameof(HasEntries));
        OnPropertyChanged(nameof(ShowEmptyState));
        OnPropertyChanged(nameof(HasAgents));
        OnPropertyChanged(nameof(HasModels));
    }

    private static string FormatCount(int value) => value.ToString("N0", CultureInfo.CurrentCulture);
}
