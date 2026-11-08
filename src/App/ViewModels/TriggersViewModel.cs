using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.App.Services;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Trigger page: lists the automations and offers a form to create and edit them. Every save goes
/// through <see cref="ITriggerService"/>, so the scheduler picks the change up immediately.
/// </summary>
public sealed partial class TriggersViewModel : ViewModelBase
{
    private readonly ITriggerService _triggers;
    private readonly IAgentConfigStore _agents;
    private readonly ILocalizationService _localization;
    private readonly IAppSettingsService _settings;
    private readonly ITriggerEditorDialogService _editorDialog;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private readonly EventHandler _triggersChangedHandler;
    private readonly EventHandler _agentsChangedHandler;
    private readonly TriggerAgentOption _noAgentOption;
    private TriggerDeliveryOption _noDeliveryOption;
    private TriggerDeliveryOption _allChatsDeliveryOption;

    private string? _editingId;
    private string _name = string.Empty;
    private string _prompt = string.Empty;
    private string _cronExpression = "0 9 * * 1-5";
    private string _filePath = string.Empty;
    private string _webhookPath = "/trigger";
    private int _webhookPort = 4599;
    private int _intervalMinutes = 60;
    private TriggerKind _kind = TriggerKind.Schedule;
    private TriggerConfirmationMode _confirmationMode = TriggerConfirmationMode.Notify;
    private int _agentIndex;
    private int _deliveryTargetIndex;
    private bool _isBusy;
    private string _statusMessage = string.Empty;
    private bool _isStatusError;

    /// <summary>Initializes a new instance of the <see cref="TriggersViewModel"/> class.</summary>
    /// <param name="triggers">Read/write facade of the configured automations.</param>
    /// <param name="agents">Source of the selectable agents.</param>
    /// <param name="localization">Localization service.</param>
    /// <param name="scheduleParser">Turns natural language into a cron expression.</param>
    /// <param name="settings">Settings that carry the approved Telegram chats.</param>
    /// <param name="editorDialog">Hosts the editor form in a modal dialog.</param>
    public TriggersViewModel(
        ITriggerService triggers,
        IAgentConfigStore agents,
        ILocalizationService localization,
        IScheduleExpressionParser scheduleParser,
        IAppSettingsService settings,
        ITriggerEditorDialogService editorDialog)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(scheduleParser);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(editorDialog);

        _triggers = triggers;
        _agents = agents;
        _localization = localization;
        _scheduleParser = scheduleParser;
        _settings = settings;
        _editorDialog = editorDialog;
        _cultureHandler = OnCultureChanged;
        _triggersChangedHandler = OnTriggersChanged;
        _agentsChangedHandler = OnAgentsChanged;

        _localization.CultureChanged += _cultureHandler;
        _triggers.Changed += _triggersChangedHandler;
        _agents.AgentsChanged += _agentsChangedHandler;

        Items.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasTriggers));

        _noAgentOption = new TriggerAgentOption(null, _localization["Trigger.NoAgent"]);
        _noDeliveryOption = new TriggerDeliveryOption(null, _localization["Trigger.DeliveryTargetNone"]);
        _allChatsDeliveryOption = new TriggerDeliveryOption(
            TriggerDeliveryTarget.ForTelegramAllChats(),
            _localization["Trigger.DeliveryTargetAllChats"]);
        Agents.Add(_noAgentOption);
        DeliveryTargets.Add(_noDeliveryOption);
        ReloadAgents();
        ReloadDeliveryTargets();
        Reload();
        ResetEditor();
        RefreshScheduleLocalizedText();
    }

    /// <summary>Gets the configured automations.</summary>
    public ObservableCollection<TriggerItemViewModel> Items { get; } = [];

    /// <summary>Gets the selectable agents, with a "no agent" entry first.</summary>
    public ObservableCollection<TriggerAgentOption> Agents { get; } = [];

    /// <summary>
    /// Gets the selectable delivery targets, with a "report only inside the app" entry first. The
    /// entries come from the approved chats of the enabled channels.
    /// </summary>
    public ObservableCollection<TriggerDeliveryOption> DeliveryTargets { get; } = [];

    /// <summary>Gets a value indicating whether any automation is configured.</summary>
    public bool HasTriggers => Items.Count > 0;

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["Trigger.Title"];

    /// <summary>Gets the localized page description.</summary>
    public string Description => _localization["Trigger.Description"];

    /// <summary>Gets the localized heading of the editor.</summary>
    public string EditorHeading => _editingId is null
        ? _localization["Trigger.NewHeading"]
        : _localization["Trigger.EditHeading"];

    /// <summary>Gets the localized label of the button that opens an empty editor.</summary>
    public string NewLabel => _localization["Trigger.NewHeading"];

    /// <summary>Gets the localized heading of the list.</summary>
    public string ListHeading => _localization["Trigger.List"];

    /// <summary>Gets the localized empty state text.</summary>
    public string EmptyState => _localization["Trigger.Empty"];

    /// <summary>Gets the localized count line.</summary>
    public string CountText => _localization.Get("Trigger.Count", Items.Count);

    /// <summary>Gets the localized label of the save button.</summary>
    public string SaveLabel => _editingId is null
        ? _localization["Common.Add"]
        : _localization["Common.Save"];

    /// <summary>Gets the localized label of the reset button.</summary>
    public string ResetLabel => _localization["Trigger.Reset"];

    /// <summary>Gets the localized label of the refresh button.</summary>
    public string RefreshLabel => _localization["Common.Refresh"];

    /// <summary>Gets the localized preview heading.</summary>
    public string PreviewHeading => _localization["Trigger.Preview"];

    /// <summary>
    /// Raised when the dialog should close; the payload tells whether the automation was saved.
    /// </summary>
    public event EventHandler<bool>? RequestClose;

    /// <summary>Gets a value indicating whether the editor is adding a new rule.</summary>
    public bool IsNew => _editingId is null;

    /// <summary>Gets or sets the name of the rule.</summary>
    public string Name
    {
        get => _name;
        set
        {
            if (SetProperty(ref _name, value))
            {
                SaveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets or sets the prompt the agent receives.</summary>
    public string Prompt
    {
        get => _prompt;
        set
        {
            if (SetProperty(ref _prompt, value))
            {
                SaveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets or sets the cron expression of a schedule rule.</summary>
    public string CronExpression
    {
        get => _cronExpression;
        set
        {
            if (SetProperty(ref _cronExpression, value))
            {
                OnPropertyChanged(nameof(PreviewText));
                OnPropertyChanged(nameof(CanValidate));
                OnPropertyChanged(nameof(DescriptionText));
            }
        }
    }

    /// <summary>Gets or sets the watched file of a file rule.</summary>
    public string FilePath
    {
        get => _filePath;
        set => SetProperty(ref _filePath, value);
    }

    /// <summary>Gets or sets the path of the webhook endpoint.</summary>
    public string WebhookPath
    {
        get => _webhookPath;
        set => SetProperty(ref _webhookPath, value);
    }

    /// <summary>Gets or sets the port of the webhook endpoint.</summary>
    public int WebhookPort
    {
        get => _webhookPort;
        set => SetProperty(ref _webhookPort, value);
    }

    /// <summary>Gets or sets the interval in minutes of an interval rule.</summary>
    public int IntervalMinutes
    {
        get => _intervalMinutes;
        set => SetProperty(ref _intervalMinutes, value);
    }

    /// <summary>Gets or sets the kind of the rule.</summary>
    public TriggerKind Kind
    {
        get => _kind;
        set
        {
            if (SetProperty(ref _kind, value))
            {
                OnPropertyChanged(nameof(KindIndex));
                OnPropertyChanged(nameof(IsSchedule));
                OnPropertyChanged(nameof(IsInterval));
                OnPropertyChanged(nameof(IsFileWatcher));
                OnPropertyChanged(nameof(IsWebhook));
                OnPropertyChanged(nameof(IsConfirmationApplicable));
                OnPropertyChanged(nameof(PreviewText));
            }
        }
    }

    /// <summary>
    /// Gets or sets the selected kind as an index; the combo box binds this instead of the enum
    /// value so a missing item can never deselect the control.
    /// </summary>
    public int KindIndex
    {
        get => (int)Kind;
        set => Kind = (TriggerKind)Math.Clamp(value, 0, 5);
    }

    /// <summary>Gets or sets how the user is involved before a run.</summary>
    public TriggerConfirmationMode ConfirmationMode
    {
        get => _confirmationMode;
        set
        {
            if (SetProperty(ref _confirmationMode, value))
            {
                OnPropertyChanged(nameof(IsSilent));
                OnPropertyChanged(nameof(IsNotify));
                OnPropertyChanged(nameof(IsConfirm));
            }
        }
    }

    /// <summary>Gets a value indicating whether a schedule field is shown.</summary>
    public bool IsSchedule => Kind == TriggerKind.Schedule;

    /// <summary>Gets a value indicating whether an interval field is shown.</summary>
    public bool IsInterval => Kind == TriggerKind.Interval;

    /// <summary>Gets a value indicating whether a file path field is shown.</summary>
    public bool IsFileWatcher => Kind == TriggerKind.FileWatcher;

    /// <summary>Gets a value indicating whether webhook fields are shown.</summary>
    public bool IsWebhook => Kind == TriggerKind.Webhook;

    /// <summary>
    /// Gets a value indicating whether the confirmation options apply.
    /// </summary>
    /// <remarks>
    /// A rule that fires on start or stop is never reported: it runs while the user is working with
    /// the application anyway, so the choice between "silent", "notify" and "ask" has no effect.
    /// </remarks>
    public bool IsConfirmationApplicable =>
        Kind is not (TriggerKind.Startup or TriggerKind.Shutdown);

    /// <summary>Gets the hint that replaces the confirmation options for lifecycle rules.</summary>
    public string ConfirmationNotApplicableHint =>
        _localization["Trigger.Confirmation.NotApplicable"];

    /// <summary>Gets a value indicating whether the "silent" mode is selected.</summary>
    public bool IsSilent
    {
        get => ConfirmationMode == TriggerConfirmationMode.Silent;
        set
        {
            if (value)
            {
                ConfirmationMode = TriggerConfirmationMode.Silent;
            }
        }
    }

    /// <summary>Gets a value indicating whether the "notify" mode is selected.</summary>
    public bool IsNotify
    {
        get => ConfirmationMode == TriggerConfirmationMode.Notify;
        set
        {
            if (value)
            {
                ConfirmationMode = TriggerConfirmationMode.Notify;
            }
        }
    }

    /// <summary>Gets a value indicating whether the "confirm" mode is selected.</summary>
    public bool IsConfirm
    {
        get => ConfirmationMode == TriggerConfirmationMode.Confirm;
        set
        {
            if (value)
            {
                ConfirmationMode = TriggerConfirmationMode.Confirm;
            }
        }
    }

    /// <summary>Gets or sets the selected agent; the index keeps the binding stable on reload.</summary>
    public int AgentIndex
    {
        get => _agentIndex;
        set
        {
            if (SetProperty(ref _agentIndex, value))
            {
                SaveCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets or sets the selected delivery target; index zero means "no delivery".</summary>
    public int DeliveryTargetIndex
    {
        get => _deliveryTargetIndex;
        set
        {
            if (SetProperty(ref _deliveryTargetIndex, value))
            {
                OnPropertyChanged(nameof(HasDeliveryTargets));
            }
        }
    }

    /// <summary>Gets a value indicating whether at least one delivery target can be chosen.</summary>
    public bool HasDeliveryTargets => DeliveryTargets.Count > 1;

    /// <summary>Gets the localized label of the delivery target field.</summary>
    public string DeliveryTargetLabel => _localization["Trigger.DeliveryTarget"];

    /// <summary>Gets the localized hint under the delivery target field.</summary>
    public string DeliveryTargetHint => _localization["Trigger.DeliveryTargetHint"];

    /// <summary>Gets a value indicating whether a cron expression can be previewed.</summary>
    public bool CanValidate => !string.IsNullOrWhiteSpace(CronExpression);

    /// <summary>Gets a localized preview of the next firings of the entered cron expression.</summary>
    public string PreviewText
    {
        get
        {
            if (Kind != TriggerKind.Schedule || !CanValidate)
            {
                return string.Empty;
            }

            if (!Core.Models.CronExpression.TryParse(CronExpression, out var cron) || cron is null)
            {
                return _localization["Trigger.Preview.Invalid"];
            }

            var now = DateTimeOffset.Now;
            var lines = new List<string>();

            for (var index = 0; index < 3; index++)
            {
                var next = cron.GetNextOccurrence(now);

                if (next is null)
                {
                    break;
                }

                lines.Add(next.Value.ToLocalTime().ToString("g"));
                now = next.Value;
            }

            return lines.Count == 0
                ? _localization["Trigger.Preview.Invalid"]
                : string.Join(Environment.NewLine, lines);
        }
    }

    /// <summary>Gets the localized label of the agent field.</summary>
    public string AgentLabel => _localization["Trigger.Agent"];

    /// <summary>Gets the localized label of the kind field.</summary>
    public string KindLabel => _localization["Trigger.Kind"];

    /// <summary>Gets the localized label of the confirmation field.</summary>
    public string ConfirmationLabel => _localization["Trigger.Confirmation"];

    /// <summary>Gets the status message of the last action, or an empty string.</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatus));
            }
        }
    }

    /// <summary>Gets a value indicating whether a status message is shown.</summary>
    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>Gets a value indicating whether the status message reports a failure.</summary>
    public bool IsStatusError
    {
        get => _isStatusError;
        private set => SetProperty(ref _isStatusError, value);
    }

    /// <summary>Gets the localized validation findings of the current input.</summary>
    public ObservableCollection<string> Issues { get; } = [];

    /// <summary>Gets a value indicating whether validation found something.</summary>
    public bool HasIssues => Issues.Count > 0;

    /// <summary>Gets a value indicating whether a save is running.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(CanAct));
                SaveCommand.NotifyCanExecuteChanged();
                ResetCommand.NotifyCanExecuteChanged();
                NewCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets a value indicating whether the buttons may be pressed.</summary>
    public bool CanAct => !IsBusy;

    /// <summary>Loads the rule back into the editor and shows the dialog.</summary>
    /// <param name="item">The card that was clicked.</param>
    public async Task BeginEditAsync(TriggerItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var trigger = item.Trigger;

        _editingId = trigger.Id;
        Name = trigger.Name;
        Prompt = trigger.Prompt;
        Kind = trigger.Kind;
        ConfirmationMode = trigger.ConfirmationMode;
        CronExpression = trigger.CronExpression ?? "0 9 * * 1-5";
        IntervalMinutes = trigger.IntervalMinutes;
        FilePath = trigger.FilePath ?? string.Empty;
        WebhookPort = trigger.WebhookPort;
        WebhookPath = trigger.WebhookPath ?? "/trigger";
        SyncScheduleEditorFromCron();

        var agentIndex = string.IsNullOrWhiteSpace(trigger.AgentId)
            ? 0
            : Agents
                .Select((option, index) => (option, index))
                .FirstOrDefault(pair => string.Equals(
                    pair.option.Id,
                    trigger.AgentId,
                    StringComparison.OrdinalIgnoreCase))
                .index;

        AgentIndex = agentIndex;
        DeliveryTargetIndex = IndexOfDeliveryTarget(trigger.DeliveryTarget);
        OnPropertyChanged(nameof(IsNew));
        OnPropertyChanged(nameof(EditorHeading));
        OnPropertyChanged(nameof(SaveLabel));
        SetStatus(null, isError: false);

        await _editorDialog.ShowAsync(this).ConfigureAwait(true);
    }

    /// <summary>Opens the editor with an empty automation.</summary>
    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task NewAsync()
    {
        ResetEditor();
        SetStatus(null, isError: false);

        await _editorDialog.ShowAsync(this).ConfigureAwait(true);
    }

    /// <summary>Clears the editor back to a new rule.</summary>
    [RelayCommand(CanExecute = nameof(CanAct))]
    private void Reset()
    {
        ResetEditor();
        SetStatus(null, isError: false);
    }

    /// <summary>Reloads the list from the settings.</summary>
    [RelayCommand]
    private void Refresh()
    {
        ReloadAgents();
        ReloadDeliveryTargets();
        Reload();
    }

    private bool CanSave => !IsBusy && !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Prompt);

    /// <summary>Validates the input and stores the rule.</summary>
    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        var candidate = BuildTrigger();
        var issues = TriggerValidator.Validate(candidate, Agents.Select(static agent => agent.Id));

        UpdateIssues(issues);

        if (issues.Count > 0)
        {
            SetStatus(_localization["Trigger.Validation.Failed"], isError: true);
            return;
        }

        IsBusy = true;
        try
        {
            if (_editingId is null)
            {
                _triggers.Add(candidate);
            }
            else
            {
                _triggers.Update(candidate);
            }

            SetStatus(_localization["Trigger.Saved"], isError: false);
            ResetEditor();
            Reload();
            RequestClose?.Invoke(this, true);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            SetStatus(_localization.Get("Trigger.SaveFailed", ex.Message), isError: true);
        }
        finally
        {
            IsBusy = false;
        }

        await Task.CompletedTask.ConfigureAwait(false);
    }

    private AgentTrigger BuildTrigger()
    {
        var agentId = Agents.Count > AgentIndex && AgentIndex >= 0
            ? Agents[AgentIndex].Id
            : null;

        return new AgentTrigger
        {
            Id = _editingId ?? Guid.NewGuid().ToString("N"),
            Name = Name.Trim(),
            Prompt = Prompt,
            Kind = Kind,
            ConfirmationMode = ConfirmationMode,
            AgentId = string.IsNullOrWhiteSpace(agentId) ? null : agentId,
            DeliveryTarget = DeliveryTargetIndex > 0 && DeliveryTargetIndex < DeliveryTargets.Count
                ? DeliveryTargets[DeliveryTargetIndex].Target
                : null,
            CronExpression = Kind == TriggerKind.Schedule ? CronExpression.Trim() : null,
            IntervalMinutes = IntervalMinutes,
            FilePath = Kind == TriggerKind.FileWatcher ? FilePath.Trim() : null,
            WebhookPort = WebhookPort,
            WebhookPath = Kind == TriggerKind.Webhook ? WebhookPath.Trim() : null,
            IsEnabled = _editingId is null || FindStored(_editingId)?.IsEnabled != false,
        };
    }

    private AgentTrigger? FindStored(string triggerId) => _triggers.Find(triggerId);

    private void UpdateIssues(IReadOnlyList<TriggerValidationIssue> issues)
    {
        Issues.Clear();

        foreach (var issue in issues)
        {
            Issues.Add(_localization[issue.MessageKey]);
        }

        OnPropertyChanged(nameof(HasIssues));
    }

    private void ResetEditor()
    {
        _editingId = null;
        Name = string.Empty;
        Prompt = string.Empty;
        Kind = TriggerKind.Schedule;
        ConfirmationMode = TriggerConfirmationMode.Notify;
        CronExpression = "0 9 * * 1-5";
        IntervalMinutes = 60;
        FilePath = string.Empty;
        WebhookPort = 4599;
        WebhookPath = "/trigger";
        AgentIndex = 0;
        DeliveryTargetIndex = 0;
        ResetScheduleEditor();
        Issues.Clear();

        OnPropertyChanged(nameof(HasIssues));
        OnPropertyChanged(nameof(IsNew));
        OnPropertyChanged(nameof(EditorHeading));
        OnPropertyChanged(nameof(SaveLabel));
    }

    /// <summary>
    /// Rebuilds the list after the trigger store reported a change. The scheduling plugin can add
    /// or change a trigger while an automation runs on a worker thread, so the rebuild is bounced
    /// onto the UI thread before it touches the bound collections.
    /// </summary>
    private void OnTriggersChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            Reload();
            return;
        }

        Dispatcher.UIThread.Post(Reload);
    }

    /// <summary>Refreshes the agent chooser; the store can report from a worker thread, too.</summary>
    private void OnAgentsChanged(object? sender, EventArgs e)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            ReloadAgents();
            return;
        }

        Dispatcher.UIThread.Post(ReloadAgents);
    }

    private void Reload()
    {
        var agents = _agents.Load().ToList();

        Items.Clear();

        foreach (var trigger in _triggers.GetAll())
        {
            var agentName = agents
                .FirstOrDefault(agent => string.Equals(
                    agent.Id,
                    trigger.AgentId,
                    StringComparison.OrdinalIgnoreCase))
                ?.Name ?? string.Empty;

            Items.Add(new TriggerItemViewModel(
                _localization,
                trigger,
                agentName,
                BeginEditAsync,
                RemoveAsync,
                RunAsync,
                ToggleAsync));
        }

        OnPropertyChanged(nameof(HasTriggers));
        OnPropertyChanged(nameof(CountText));
    }

    private void ReloadAgents()
    {
        var stored = _agents.Load();
        var selectedId = Agents.Count > AgentIndex && AgentIndex >= 0
            ? Agents[AgentIndex].Id
            : null;

        Agents.Clear();
        Agents.Add(_noAgentOption);

        foreach (var agent in stored)
        {
            Agents.Add(new TriggerAgentOption(agent.Id, agent.Name));
        }

        var index = selectedId is null
            ? 0
            : Agents
                .Select((option, position) => (option, position))
                .FirstOrDefault(pair => string.Equals(pair.option.Id, selectedId, StringComparison.OrdinalIgnoreCase))
                .position;

        AgentIndex = index;
    }

    private void ReloadDeliveryTargets()
    {
        var selected = DeliveryTargetIndex >= 0 && DeliveryTargetIndex < DeliveryTargets.Count
            ? DeliveryTargets[DeliveryTargetIndex].Target
            : null;

        DeliveryTargets.Clear();
        DeliveryTargets.Add(_noDeliveryOption);

        var chats = _settings.Current.Telegram.AllowedChats;

        // "All chats" only makes sense while the channel has at least one approved recipient.
        if (chats.Count > 0)
        {
            _allChatsDeliveryOption = new TriggerDeliveryOption(
                TriggerDeliveryTarget.ForTelegramAllChats(),
                _localization["Trigger.DeliveryTargetAllChats"]);
            DeliveryTargets.Add(_allChatsDeliveryOption);
        }

        foreach (var chat in chats)
        {
            DeliveryTargets.Add(new TriggerDeliveryOption(
                TriggerDeliveryTarget.ForTelegram(chat.ChatId),
                chat.Label));
        }

        DeliveryTargetIndex = IndexOfDeliveryTarget(selected);
        OnPropertyChanged(nameof(HasDeliveryTargets));
    }

    private int IndexOfDeliveryTarget(string? target)
    {
        if (string.IsNullOrWhiteSpace(target))
        {
            return 0;
        }

        for (var position = 0; position < DeliveryTargets.Count; position++)
        {
            if (string.Equals(DeliveryTargets[position].Target, target.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return position;
            }
        }

        // A chat that was revoked since the trigger was saved falls back to "only report inside the
        // app" instead of silently pointing at nothing.
        return 0;
    }

    private async Task RemoveAsync(TriggerItemViewModel item)
    {
        try
        {
            _triggers.Remove(item.Trigger.Id);
            SetStatus(_localization["Trigger.Deleted"], isError: false);
            Reload();
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            SetStatus(_localization.Get("Trigger.SaveFailed", ex.Message), isError: true);
        }

        await Task.CompletedTask.ConfigureAwait(false);
    }

    private async Task RunAsync(TriggerItemViewModel item)
    {
        var record = await _triggers.RunNowAsync(item.Trigger.Id);

        if (record is null)
        {
            SetStatus(_localization["Trigger.RunMissing"], isError: true);
            return;
        }

        SetStatus(
            _localization.Get($"Trigger.Run.{record.Outcome}", record.Message ?? string.Empty),
            isError: record.Outcome is TriggerRunOutcome.Failed or TriggerRunOutcome.Invalid);
    }

    private async Task ToggleAsync(TriggerItemViewModel item)
    {
        var copy = item.Trigger.Clone();
        copy.IsEnabled = !copy.IsEnabled;

        try
        {
            _triggers.Update(copy);
            Reload();
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            SetStatus(_localization.Get("Trigger.SaveFailed", ex.Message), isError: true);
        }

        await Task.CompletedTask.ConfigureAwait(false);
    }

    private void SetStatus(string? message, bool isError)
    {
        StatusMessage = message ?? string.Empty;
        IsStatusError = isError;
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e) => RefreshLocalizedText();

    private void RefreshLocalizedText()
    {
        if (Agents.Count > 0 && Agents[0].Id is null)
        {
            Agents[0] = new TriggerAgentOption(null, _localization["Trigger.NoAgent"]);
        }

        _noDeliveryOption = new TriggerDeliveryOption(null, _localization["Trigger.DeliveryTargetNone"]);
        if (DeliveryTargets.Count > 0 && DeliveryTargets[0].Target is null)
        {
            DeliveryTargets[0] = _noDeliveryOption;
        }

        _allChatsDeliveryOption = new TriggerDeliveryOption(
            TriggerDeliveryTarget.ForTelegramAllChats(),
            _localization["Trigger.DeliveryTargetAllChats"]);

        for (var position = 0; position < DeliveryTargets.Count; position++)
        {
            if (TriggerDeliveryTarget.IsTelegramAllChats(DeliveryTargets[position].Target))
            {
                DeliveryTargets[position] = _allChatsDeliveryOption;
                break;
            }
        }

        foreach (var item in Items)
        {
            item.RefreshLocalizedText();
        }

        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(EditorHeading));
        OnPropertyChanged(nameof(ListHeading));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(SaveLabel));
        OnPropertyChanged(nameof(NewLabel));
        OnPropertyChanged(nameof(ResetLabel));
        OnPropertyChanged(nameof(RefreshLabel));
        OnPropertyChanged(nameof(PreviewHeading));
        OnPropertyChanged(nameof(AgentLabel));
        OnPropertyChanged(nameof(DeliveryTargetLabel));
        OnPropertyChanged(nameof(DeliveryTargetHint));
        OnPropertyChanged(nameof(KindLabel));
        OnPropertyChanged(nameof(ConfirmationLabel));
        OnPropertyChanged(nameof(ConfirmationNotApplicableHint));
        OnPropertyChanged(nameof(PreviewText));
        RefreshScheduleLocalizedText();
    }
}

/// <summary>An entry of the agent picker on the trigger page.</summary>
/// <param name="Id">Identifier of the agent, or <see langword="null"/> for "no agent".</param>
/// <param name="Name">Display name of the agent.</param>
public sealed record TriggerAgentOption(string? Id, string Name)
{
    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>An entry of the delivery target picker on the trigger page.</summary>
/// <param name="Target">Neutral target (<c>channel:address</c>), or <see langword="null"/> for "no delivery".</param>
/// <param name="Label">Display label of the chat.</param>
public sealed record TriggerDeliveryOption(string? Target, string Label)
{
    /// <inheritdoc />
    public override string ToString() => Label;
}
