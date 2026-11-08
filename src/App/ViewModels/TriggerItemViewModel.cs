using System;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One configured automation on the trigger page: what it does, when it fires next and the actions
/// that act on it. Text is resolved on access so a language switch only needs a refresh.
/// </summary>
public sealed partial class TriggerItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly Func<TriggerItemViewModel, Task> _edit;
    private readonly Func<TriggerItemViewModel, Task> _remove;
    private readonly Func<TriggerItemViewModel, Task> _run;
    private readonly Func<TriggerItemViewModel, Task> _toggle;

    private AgentTrigger _trigger;
    private string _agentName = string.Empty;
    private bool _isBusy;

    /// <param name="localization">Localization service.</param>
    /// <param name="trigger">The stored rule.</param>
    /// <param name="agentName">Display name of the agent, or an empty string.</param>
    /// <param name="edit">Loads the rule into the editor.</param>
    /// <param name="remove">Deletes the rule.</param>
    /// <param name="run">Runs the rule once.</param>
    /// <param name="toggle">Enables or disables the rule.</param>
    public TriggerItemViewModel(
        ILocalizationService localization,
        AgentTrigger trigger,
        string agentName,
        Func<TriggerItemViewModel, Task> edit,
        Func<TriggerItemViewModel, Task> remove,
        Func<TriggerItemViewModel, Task> run,
        Func<TriggerItemViewModel, Task> toggle)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(remove);
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(toggle);

        _localization = localization;
        _trigger = trigger;
        _agentName = agentName;
        _edit = edit;
        _remove = remove;
        _run = run;
        _toggle = toggle;
    }

    /// <summary>Gets the rule behind the card.</summary>
    public AgentTrigger Trigger => _trigger;

    /// <summary>Gets the name of the rule.</summary>
    public string Name => _trigger.Name;

    /// <summary>Gets the display name of the agent, or a placeholder when none is set.</summary>
    public string AgentText => string.IsNullOrWhiteSpace(_agentName)
        ? _localization["Trigger.NoAgent"]
        : _agentName;

    /// <summary>Gets the localized kind of the rule.</summary>
    public string KindText => _localization[$"Trigger.Kind.{_trigger.Kind}"];

    /// <summary>
    /// Gets the localized confirmation mode.
    /// </summary>
    /// <remarks>
    /// A rule that fires on start or stop never reports its result, so the card always claims the
    /// silent mode - showing "notify" there would promise a message that never arrives.
    /// </remarks>
    public string ConfirmationText => _trigger.Kind is TriggerKind.Startup or TriggerKind.Shutdown
        ? _localization[$"Trigger.Confirmation.{TriggerConfirmationMode.Silent}"]
        : _localization[$"Trigger.Confirmation.{_trigger.ConfirmationMode}"];

    /// <summary>Gets a human readable description of when the rule fires.</summary>
    public string ScheduleText => _trigger.Kind switch
    {
        TriggerKind.Startup => _localization["Trigger.Schedule.Startup"],
        TriggerKind.Schedule => string.IsNullOrWhiteSpace(_trigger.CronExpression)
            ? _localization["Trigger.Schedule.None"]
            : _localization.Get("Trigger.Schedule.Cron", _trigger.CronExpression!),
        TriggerKind.Interval => _localization.Get("Trigger.Schedule.Interval", _trigger.IntervalMinutes),
        TriggerKind.FileWatcher => string.IsNullOrWhiteSpace(_trigger.FilePath)
            ? _localization["Trigger.Schedule.None"]
            : _localization.Get("Trigger.Schedule.File", _trigger.FilePath!),
        TriggerKind.Webhook => _localization.Get(
            "Trigger.Schedule.Webhook",
            _trigger.WebhookPort,
            _trigger.WebhookPath ?? "/trigger"),
        TriggerKind.Shutdown => _localization["Trigger.Schedule.Shutdown"],
        _ => _localization["Trigger.Schedule.None"],
    };

    /// <summary>Gets the next due time as a localized line, or an empty string.</summary>
    public string NextRunText
    {
        get
        {
            var next = ComputeNextRun();

            return next is null
                ? string.Empty
                : _localization.Get("Trigger.NextRun", next.Value.ToLocalTime().ToString("g"));
        }
    }

    /// <summary>Gets a value indicating whether a next run can be shown.</summary>
    public bool HasNextRun => ComputeNextRun() is not null;

    /// <summary>Gets a value indicating whether the rule is enabled.</summary>
    public bool IsEnabled => _trigger.IsEnabled;

    /// <summary>Gets the localized label of the enable switch.</summary>
    public string EnabledLabel => _localization["Trigger.Enabled"];

    /// <summary>Gets the localized label of the edit action.</summary>
    public string EditLabel => _localization["Common.Edit"];

    /// <summary>Gets the localized label of the delete action.</summary>
    public string RemoveLabel => _localization["Common.Remove"];

    /// <summary>Gets the localized label of the run action.</summary>
    public string RunLabel => _localization["Trigger.RunNow"];

    /// <summary>Gets the localized label of the enable switch, depending on the current state.</summary>
    public string ToggleLabel => IsEnabled
        ? _localization["Trigger.Disable"]
        : _localization["Trigger.Enable"];

    /// <summary>Gets a value indicating whether an action is running.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanAct));
                RunCommand.NotifyCanExecuteChanged();
                RemoveCommand.NotifyCanExecuteChanged();
                EditCommand.NotifyCanExecuteChanged();
                ToggleCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets a value indicating whether the buttons may be pressed.</summary>
    public bool CanAct => !IsBusy;

    /// <summary>Replaces the displayed state.</summary>
    /// <param name="trigger">Fresh rule.</param>
    /// <param name="agentName">Display name of the agent.</param>
    public void Update(AgentTrigger trigger, string agentName)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        _trigger = trigger;
        _agentName = agentName;

        OnPropertyChanged(nameof(Trigger));
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(AgentText));
        OnPropertyChanged(nameof(KindText));
        OnPropertyChanged(nameof(ConfirmationText));
        OnPropertyChanged(nameof(ScheduleText));
        OnPropertyChanged(nameof(NextRunText));
        OnPropertyChanged(nameof(HasNextRun));
        OnPropertyChanged(nameof(IsEnabled));
    }
    /// <summary>Notifies the bound view that the localized texts changed.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(AgentText));
        OnPropertyChanged(nameof(KindText));
        OnPropertyChanged(nameof(ConfirmationText));
        OnPropertyChanged(nameof(ScheduleText));
        OnPropertyChanged(nameof(NextRunText));
        OnPropertyChanged(nameof(HasNextRun));
        OnPropertyChanged(nameof(EnabledLabel));
        OnPropertyChanged(nameof(EditLabel));
        OnPropertyChanged(nameof(RemoveLabel));
        OnPropertyChanged(nameof(RunLabel));
        OnPropertyChanged(nameof(ToggleLabel));
    }

    private DateTimeOffset? ComputeNextRun()
    {
        if (!_trigger.IsEnabled)
        {
            return null;
        }

        var now = DateTimeOffset.Now;

        switch (_trigger.Kind)
        {
            case TriggerKind.Interval:
                return now.AddMinutes(Math.Max(1, _trigger.IntervalMinutes));

            case TriggerKind.Schedule:
                return CronExpression.TryParse(_trigger.CronExpression, out var cron) && cron is not null
                    ? cron.GetNextOccurrence(now)
                    : null;

            default:
                return null;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAct))]
    private Task EditAsync() => _edit(this);

    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task RemoveAsync()
    {
        IsBusy = true;
        try
        {
            await _remove(this);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task RunAsync()
    {
        IsBusy = true;
        try
        {
            await _run(this);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task ToggleAsync()
    {
        IsBusy = true;
        try
        {
            await _toggle(this);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
