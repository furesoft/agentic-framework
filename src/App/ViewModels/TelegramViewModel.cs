using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Telegram;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One entry of the agent choice on the Telegram page.
/// </summary>
/// <param name="Id">Identifier of the agent, or an empty string for "use the active agent".</param>
/// <param name="Name">Label shown in the drop-down.</param>
public sealed record TelegramAgentOption(string Id, string Name);

/// <summary>
/// One entry of the approval choice on the Telegram page.
/// </summary>
/// <param name="Mode">Approval mode.</param>
/// <param name="Name">Localized label.</param>
public sealed record TelegramApprovalOption(ToolApprovalMode Mode, string Name);

/// <summary>
/// One row of the allowed-chat list: the name a chat was approved under, its identifier and the
/// button that takes it off the list again.
/// </summary>
public sealed class TelegramAllowedChatItem
{
    /// <summary>Initializes a new instance of the <see cref="TelegramAllowedChatItem"/> class.</summary>
    /// <param name="chatId">Chat identifier reported by Telegram.</param>
    /// <param name="label">Display name, or the identifier when no name is known.</param>
    /// <param name="revokeLabel">Localized label of the revoke button.</param>
    /// <param name="revoke">Called with the identifier when the entry is revoked.</param>
    public TelegramAllowedChatItem(string chatId, string label, string revokeLabel, Action<string> revoke)
    {
        ArgumentNullException.ThrowIfNull(revoke);

        ChatId = chatId;
        Label = label;
        RevokeLabel = revokeLabel;
        RevokeCommand = new RelayCommand(() => revoke(ChatId));
    }

    /// <summary>Gets the chat identifier reported by Telegram.</summary>
    public string ChatId { get; }

    /// <summary>Gets the name the chat was approved under, or its identifier when no name is known.</summary>
    public string Label { get; }

    /// <summary>Gets a value indicating whether a real name is shown next to the identifier.</summary>
    public bool HasName => !string.Equals(Label, ChatId, StringComparison.Ordinal);

    /// <summary>Gets the label of the revoke button.</summary>
    public string RevokeLabel { get; }

    /// <summary>Gets the command that removes the chat from the allow-list.</summary>
    public IRelayCommand RevokeCommand { get; }
}

/// <summary>
/// Settings page of the Telegram channel: credentials, the allow-list, the answering agent and the
/// live state of the running bridge.
/// </summary>
/// <remarks>
/// The page owns no polling logic of its own. It writes into <see cref="Settings.Telegram"/> and then
/// asks the bridge to apply the new state, so starting or stopping the channel never needs a restart
/// of the application. The bridge reports its state through events; because those come from a
/// background thread the page marshals them onto the UI thread before touching any bound property.
/// </remarks>
public sealed partial class TelegramViewModel : ViewModelBase
{
    private readonly IAppSettingsService _settings;
    private readonly ITelegramBridge _bridge;
    private readonly ISecretProtector _protector;
    private readonly IAgentConfigStore _agents;
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    private string _token = string.Empty;
    private string _transcriptionEndpoint = string.Empty;
    private string _transcriptionModel = string.Empty;
    private string _transcriptionApiKey = string.Empty;
    private bool _isBusy;
    private string _statusMessage = string.Empty;
    private bool _isStatusError;

    /// <summary>Initializes a new instance of the <see cref="TelegramViewModel"/> class.</summary>
    /// <param name="settings">Settings that own the channel configuration.</param>
    /// <param name="bridge">Bridge that runs the channel.</param>
    /// <param name="protector">Protector used for the token fields.</param>
    /// <param name="agents">Store that supplies the agent list.</param>
    /// <param name="localization">Localization service.</param>
    public TelegramViewModel(
        IAppSettingsService settings,
        ITelegramBridge bridge,
        ISecretProtector protector,
        IAgentConfigStore agents,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(bridge);
        ArgumentNullException.ThrowIfNull(protector);
        ArgumentNullException.ThrowIfNull(agents);
        ArgumentNullException.ThrowIfNull(localization);

        _settings = settings;
        _bridge = bridge;
        _protector = protector;
        _agents = agents;
        _localization = localization;
        _cultureHandler = (_, _) => RefreshLocalizedText();

        _localization.CultureChanged += _cultureHandler;
        _bridge.StateChanged += OnBridgeStateChanged;
        _bridge.ActivityChanged += OnBridgeActivityChanged;
        _bridge.AllowedChatsChanged += OnAllowedChatsChanged;
        _agents.AgentsChanged += OnAgentsChanged;

        LoadFromSettings();
        ReloadAllowedChats();
        ReloadAgents();
        ReloadApprovalOptions();
    }

    /// <summary>Gets the heading of the page.</summary>
    public string Title => _localization["Telegram.Page.Title"];

    /// <summary>Gets the description below the heading.</summary>
    public string Description => _localization["Telegram.Page.Subtitle"];

    /// <summary>Gets the heading of the connection section.</summary>
    public string ConnectionHeading => _localization["Telegram.Section.Connection"];

    /// <summary>Gets the heading of the speech section.</summary>
    public string SpeechHeading => _localization["Telegram.Section.Speech"];

    /// <summary>Gets the heading of the status section.</summary>
    public string StatusHeading => _localization["Telegram.Section.Status"];

    /// <summary>Gets the label of the save button.</summary>
    public string SaveLabel => _localization["Common.Save"];

    /// <summary>Gets the label of the test button.</summary>
    public string TestLabel => _localization["Telegram.Test"];

    /// <summary>Gets the label of the start button.</summary>
    public string StartLabel => _localization["Telegram.Start"];

    /// <summary>Gets the label of the stop button.</summary>
    public string StopLabel => _localization["Telegram.Stop"];

    /// <summary>Gets the selectable agents, starting with "active agent".</summary>
    public ObservableCollection<TelegramAgentOption> AgentOptions { get; } = [];

    /// <summary>Gets the selectable approval modes.</summary>
    public ObservableCollection<TelegramApprovalOption> ApprovalOptions { get; } = [];

    /// <summary>Gets or sets a value indicating whether the channel should run.</summary>
    public bool Enabled
    {
        get => _settings.Current.Telegram.Enabled;
        set
        {
            if (_settings.Current.Telegram.Enabled == value)
            {
                return;
            }

            _settings.Current.Telegram.Enabled = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets or sets the bot token as typed by the user.</summary>
    public string Token
    {
        get => _token;
        set => SetProperty(ref _token, value);
    }

    /// <summary>Gets the chats that may talk to the bot, with the name they were approved under.</summary>
    public ObservableCollection<TelegramAllowedChatItem> AllowedChats { get; } = [];

    /// <summary>Gets a value indicating whether the allow-list has entries.</summary>
    public bool HasAllowedChats => AllowedChats.Count > 0;

    /// <summary>Gets the explanation shown instead of the empty list.</summary>
    public string NoAllowedChatsHint => _localization["Telegram.AllowedChats.Empty"];

    /// <summary>Gets the label above the allow-list.</summary>
    public string AllowedChatsHeading => _localization["Telegram.AllowedChats"];

    /// <summary>Gets the hint under the allow-list.</summary>
    public string AllowedChatsHint => _localization["Telegram.AllowedChats.Hint"];

    /// <summary>Gets the label of the button that revokes one chat.</summary>
    public string RevokeChatLabel => _localization["Telegram.AllowedChats.Revoke"];

    /// <summary>Gets or sets the selected agent; an empty id means "use the active agent".</summary>
    public TelegramAgentOption? SelectedAgent
    {
        get => AgentOptions.FirstOrDefault(option =>
            string.Equals(option.Id, _settings.Current.Telegram.AgentId ?? string.Empty, StringComparison.Ordinal))
            ?? AgentOptions.FirstOrDefault();
        set
        {
            if (value is null)
            {
                return;
            }

            _settings.Current.Telegram.AgentId = string.IsNullOrWhiteSpace(value.Id) ? null : value.Id;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets or sets the approval mode used for Telegram runs.</summary>
    public TelegramApprovalOption? SelectedApproval
    {
        get => ApprovalOptions.FirstOrDefault(option => option.Mode == _settings.Current.Telegram.ToolApprovalMode)
            ?? ApprovalOptions.FirstOrDefault();
        set
        {
            if (value is null)
            {
                return;
            }

            _settings.Current.Telegram.ToolApprovalMode = value.Mode;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets or sets the transcription endpoint.</summary>
    public string TranscriptionEndpoint
    {
        get => _transcriptionEndpoint;
        set => SetProperty(ref _transcriptionEndpoint, value);
    }

    /// <summary>Gets or sets the transcription model.</summary>
    public string TranscriptionModel
    {
        get => _transcriptionModel;
        set => SetProperty(ref _transcriptionModel, value);
    }

    /// <summary>Gets or sets the transcription key as typed by the user.</summary>
    public string TranscriptionApiKey
    {
        get => _transcriptionApiKey;
        set => SetProperty(ref _transcriptionApiKey, value);
    }

    /// <summary>Gets or sets a value indicating whether answers are also spoken.</summary>
    public bool ReplyWithVoice
    {
        get => _settings.Current.Telegram.ReplyWithVoice;
        set
        {
            if (_settings.Current.Telegram.ReplyWithVoice == value)
            {
                return;
            }

            _settings.Current.Telegram.ReplyWithVoice = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets a value indicating whether a save or test is running.</summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!SetProperty(ref _isBusy, value))
            {
                return;
            }

            OnPropertyChanged(nameof(CanAct));
            SaveCommand.NotifyCanExecuteChanged();
            TestCommand.NotifyCanExecuteChanged();
        }
    }

    /// <summary>Gets a value indicating whether the buttons may be pressed.</summary>
    public bool CanAct => !IsBusy;

    /// <summary>Gets the state of the channel as a sentence.</summary>
    public string StateText => _localization.Get("Telegram.Status.State", StateLabel(_bridge.State));

    /// <summary>Gets the identity line, or an empty string while it is unknown.</summary>
    public string IdentityText => _bridge.Identity is { } identity
        ? _localization.Get("Telegram.Status.Identity", $"@{identity.UserName}")
        : string.Empty;

    /// <summary>Gets a value indicating whether the identity is known.</summary>
    public bool HasIdentity => _bridge.Identity is not null;

    /// <summary>Gets the counter of handled messages.</summary>
    public string MessagesText => _localization.Get("Telegram.Status.Messages", _bridge.HandledMessages);

    /// <summary>Gets the last error, or an empty string.</summary>
    public string LastErrorText => string.IsNullOrWhiteSpace(_bridge.LastError)
        ? string.Empty
        : _localization.Get("Telegram.Status.LastError", _bridge.LastError!);

    /// <summary>Gets a value indicating whether an error is shown.</summary>
    public bool HasLastError => !string.IsNullOrWhiteSpace(_bridge.LastError);

    /// <summary>
    /// Gets a value indicating whether the channel runs without an allow-list and therefore only
    /// answers unknown chats with their id.
    /// </summary>
    public bool IsDiscoveryMode => _settings.Current.Telegram.IsDiscoveryMode;

    /// <summary>Gets the explanation shown while the channel runs in discovery mode.</summary>
    public string DiscoveryHint => _localization["Telegram.Hint.Discovery"];

    /// <summary>Gets or sets the short feedback line under the buttons.</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (!SetProperty(ref _statusMessage, value))
            {
                return;
            }

            OnPropertyChanged(nameof(HasStatus));
        }
    }

    /// <summary>Gets a value indicating whether a feedback line is shown.</summary>
    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>Gets or sets a value indicating whether the feedback line reports a failure.</summary>
    public bool IsStatusError
    {
        get => _isStatusError;
        private set => SetProperty(ref _isStatusError, value);
    }

    /// <summary>Gets a value indicating whether the machine can store secrets at all.</summary>
    public bool CanStoreSecret => _protector.IsAvailable;

    /// <summary>Writes the form into the settings and applies them to the running channel.</summary>
    /// <returns>A task that completes when the channel reacted.</returns>
    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task SaveAsync()
    {
        IsBusy = true;

        try
        {
            var channel = _settings.Current.Telegram;

            channel.Enabled = Enabled;
            channel.SetBotToken(Token, _protector);
            channel.SetTranscriptionApiKey(TranscriptionApiKey, _protector);
            channel.NormalizeAllowedChatIds();
            channel.TranscriptionEndpoint = string.IsNullOrWhiteSpace(TranscriptionEndpoint)
                ? null
                : TranscriptionEndpoint.Trim();
            channel.TranscriptionModel = string.IsNullOrWhiteSpace(TranscriptionModel)
                ? null
                : TranscriptionModel.Trim();

            _settings.Save();

            await _bridge.ApplySettingsAsync().ConfigureAwait(true);

            ShowInfo(_localization["Common.Save"]);
            RaiseStatusProperties();
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Checks the typed token without touching the running channel.</summary>
    /// <returns>A task that completes when the check finished.</returns>
    [RelayCommand(CanExecute = nameof(CanAct))]
    private async Task TestAsync()
    {
        if (string.IsNullOrWhiteSpace(Token))
        {
            ShowError(_localization["Telegram.Error.NoToken"]);
            return;
        }

        IsBusy = true;

        try
        {
            var identity = await _bridge.TestConnectionAsync(Token).ConfigureAwait(true);

            if (identity is null)
            {
                ShowError(_localization["Telegram.Test.Failed"]);
                return;
            }

            ShowInfo(_localization.Get("Telegram.Test.Success", $"@{identity.UserName}"));
        }
        catch (Exception ex)
        {
            ShowError(_localization.Get("Telegram.Error.Generic", ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Starts the channel with the stored settings.</summary>
    /// <returns>A task that completes when the bridge reacted.</returns>
    [RelayCommand]
    private async Task StartAsync()
    {
        await _bridge.StartAsync().ConfigureAwait(true);
        RaiseStatusProperties();
    }

    /// <summary>Stops the channel; a message being processed still finishes.</summary>
    /// <returns>A task that completes when the bridge stopped.</returns>
    [RelayCommand]
    private async Task StopAsync()
    {
        await _bridge.StopAsync().ConfigureAwait(true);
        RaiseStatusProperties();
    }

    private void LoadFromSettings()
    {
        var channel = _settings.Current.Telegram;

        _token = channel.ResolveBotToken(_protector) ?? string.Empty;
        _transcriptionEndpoint = channel.TranscriptionEndpoint ?? string.Empty;
        _transcriptionModel = channel.TranscriptionModel ?? string.Empty;
        _transcriptionApiKey = channel.ResolveTranscriptionApiKey(_protector) ?? string.Empty;
    }

    private void ReloadAgents()
    {
        AgentOptions.Clear();
        AgentOptions.Add(new TelegramAgentOption(string.Empty, _localization["Chat.AgentLabel"]));

        try
        {
            foreach (var agent in _agents.Load())
            {
                AgentOptions.Add(new TelegramAgentOption(agent.Id, agent.Name));
            }
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            ShowError(_localization.Get("Telegram.Error.Generic", ex.Message));
        }

        OnPropertyChanged(nameof(SelectedAgent));
    }

    private void ReloadApprovalOptions()
    {
        ApprovalOptions.Clear();
        ApprovalOptions.Add(new TelegramApprovalOption(ToolApprovalMode.Autopilot, _localization["ToolApproval.Autopilot"]));
        ApprovalOptions.Add(new TelegramApprovalOption(ToolApprovalMode.AllowForSession, _localization["ToolApproval.AllowForSession"]));
        ApprovalOptions.Add(new TelegramApprovalOption(ToolApprovalMode.Manual, _localization["ToolApproval.Manual"]));

        OnPropertyChanged(nameof(SelectedApproval));
    }

    private string StateLabel(TelegramBridgeState state) => state switch
    {
        TelegramBridgeState.Starting => _localization["Telegram.State.Starting"],
        TelegramBridgeState.Running => _localization["Telegram.State.Running"],
        TelegramBridgeState.Conflict => _localization["Telegram.State.Conflict"],
        TelegramBridgeState.Failed => _localization["Telegram.State.Failed"],
        _ => _localization["Telegram.State.Stopped"],
    };

    private void OnBridgeStateChanged(object? sender, TelegramBridgeState state)
        => Dispatcher.UIThread.Post(RaiseStatusProperties);

    private void OnBridgeActivityChanged(object? sender, EventArgs e)
        => Dispatcher.UIThread.Post(RaiseStatusProperties);

    private void OnAllowedChatsChanged(object? sender, EventArgs e)
        => Dispatcher.UIThread.Post(() =>
        {
            ReloadAllowedChats();
            RaiseStatusProperties();
        });

    private void ReloadAllowedChats()
    {
        AllowedChats.Clear();

        foreach (var entry in _settings.Current.Telegram.AllowedChats)
        {
            AllowedChats.Add(new TelegramAllowedChatItem(entry.ChatId, entry.Label, RevokeChatLabel, RevokeChat));
        }

        OnPropertyChanged(nameof(HasAllowedChats));
    }

    private void RevokeChat(string chatId)
    {
        if (!_settings.Current.Telegram.Revoke(chatId))
        {
            return;
        }

        _settings.Save();
        ReloadAllowedChats();
        RaiseStatusProperties();
    }

    private void OnAgentsChanged(object? sender, EventArgs e)
        => Dispatcher.UIThread.Post(() =>
        {
            ReloadAgents();
            ReloadApprovalOptions();
        });

    private void RaiseStatusProperties()
    {
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(IdentityText));
        OnPropertyChanged(nameof(HasIdentity));
        OnPropertyChanged(nameof(MessagesText));
        OnPropertyChanged(nameof(LastErrorText));
        OnPropertyChanged(nameof(HasLastError));
        OnPropertyChanged(nameof(IsDiscoveryMode));
        OnPropertyChanged(nameof(DiscoveryHint));
        OnPropertyChanged(nameof(Enabled));
    }

    private void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(ConnectionHeading));
        OnPropertyChanged(nameof(SpeechHeading));
        OnPropertyChanged(nameof(StatusHeading));
        OnPropertyChanged(nameof(SaveLabel));
        OnPropertyChanged(nameof(TestLabel));
        OnPropertyChanged(nameof(StartLabel));
        OnPropertyChanged(nameof(StopLabel));
        OnPropertyChanged(nameof(AllowedChatsHeading));
        OnPropertyChanged(nameof(AllowedChatsHint));
        OnPropertyChanged(nameof(NoAllowedChatsHint));
        OnPropertyChanged(nameof(RevokeChatLabel));
        RaiseStatusProperties();

        ReloadAgents();
        ReloadApprovalOptions();
    }

    private void ShowInfo(string message)
    {
        StatusMessage = message;
        IsStatusError = false;
    }

    private void ShowError(string message)
    {
        StatusMessage = message;
        IsStatusError = true;
    }
}
