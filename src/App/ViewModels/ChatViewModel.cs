using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Chat page: message history, streamed answers from the active provider and a stop button.
/// The active agent can be switched while a conversation is open; the next request then uses
/// that agent's model, temperature, system prompt and plugin selection.
/// </summary>
public sealed partial class ChatViewModel : ViewModelBase
{
    /// <summary>Maximum number of characters of the first user message kept as automatic title.</summary>
    private const int AutoTitleLength = 60;

    private readonly ILocalizationService _localization;
    private readonly ISemanticKernelService _kernel;
    private readonly IAgentConfigStore _agentStore;
    private readonly ILlmAvailabilityService _availability;
    private readonly IChatSessionStore _sessionStore;
    private readonly IClipboardWriter _clipboardWriter;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private readonly EventHandler _agentsChangedHandler;
    private readonly EventHandler<LlmAvailabilityChangedEventArgs> _availabilityHandler;

    private CancellationTokenSource? _cancellation;
    private bool _isReloadingAgents;

    /// <summary>Initializes a new instance of the <see cref="ChatViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="kernel">Kernel service used to stream answers.</param>
    /// <param name="agentStore">Store that supplies the selectable agents.</param>
    /// <param name="availability">
    /// Tracks whether the configured service answers. An unreachable service disables the chat
    /// instead of letting the first message fail.
    /// </param>
    /// <param name="sessionStore">Store that persists the conversations.</param>
    /// <param name="clipboardWriter">Clipboard used by the copy commands of a bubble.</param>
    public ChatViewModel(
        ILocalizationService localization,
        ISemanticKernelService kernel,
        IAgentConfigStore agentStore,
        ILlmAvailabilityService availability,
        IChatSessionStore sessionStore,
        IClipboardWriter clipboardWriter)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(agentStore);
        ArgumentNullException.ThrowIfNull(availability);
        ArgumentNullException.ThrowIfNull(sessionStore);
        ArgumentNullException.ThrowIfNull(clipboardWriter);

        _localization = localization;
        _kernel = kernel;
        _agentStore = agentStore;
        _availability = availability;
        _sessionStore = sessionStore;
        _clipboardWriter = clipboardWriter;

        // The localization service keeps culture handlers in a weak-reference list,
        // so a plain lambda/method group would be collected. Holding the delegate here
        // keeps the subscription alive for the lifetime of the view model.
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        _agentsChangedHandler = OnAgentsChanged;
        _agentStore.AgentsChanged += _agentsChangedHandler;

        _availabilityHandler = OnAvailabilityChanged;
        _availability.AvailabilityChanged += _availabilityHandler;

        Messages.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsEmpty));
        Agents.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasAgents));

        ReloadAgents();
        ReloadSessions();
    }

    /// <summary>Gets the rendered message history.</summary>
    public ObservableCollection<ChatMessageItemViewModel> Messages { get; } = [];

    /// <summary>Gets the agents offered by the switcher.</summary>
    public ObservableCollection<AgentConfig> Agents { get; } = [];

    /// <summary>Gets the known conversations, most recently used last.</summary>
    public ObservableCollection<ChatSession> Sessions { get; } = [];

    /// <summary>Gets a value indicating whether at least one agent exists.</summary>
    public bool HasAgents => Agents.Count > 0;

    /// <summary>Gets a value indicating whether the history is empty.</summary>
    public bool IsEmpty => Messages.Count == 0;

    /// <summary>Gets a value indicating whether a status message is shown.</summary>
    public bool HasStatus => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["Chat.Title"];

    /// <summary>Gets the localized watermark of the input box.</summary>
    public string InputPlaceholder => _localization["Chat.InputPlaceholder"];

    /// <summary>Gets the localized send label.</summary>
    public string SendLabel => _localization["Chat.Send"];

    /// <summary>Gets the localized stop label.</summary>
    public string StopLabel => _localization["Chat.Stop"];

    /// <summary>Gets the localized clear label.</summary>
    public string ClearLabel => _localization["Chat.Clear"];

    /// <summary>Gets the localized empty-state text.</summary>
    public string EmptyState => _localization["Chat.EmptyState"];

    /// <summary>Gets the localized label in front of the agent switcher.</summary>
    public string AgentLabel => _localization["Chat.AgentLabel"];

    /// <summary>Gets the localized placeholder of the agent switcher.</summary>
    public string AgentPlaceholder => _localization["Chat.AgentPlaceholder"];

    /// <summary>Gets the localized hint shown when no agent exists yet.</summary>
    public string NoAgentsHint => _localization["Chat.NoAgents"];

    /// <summary>Gets a value indicating whether the chat is blocked because the service is down.</summary>
    public bool IsServiceUnavailable => !_availability.IsAvailable;

    /// <summary>Gets the localized headline of the offline banner.</summary>
    public string ServiceUnavailableTitle => _localization["Chat.ServiceUnavailable.Title"];

    /// <summary>
    /// Gets the localized explanation of the offline banner, naming the configured endpoint and the
    /// concrete reason the check failed.
    /// </summary>
    public string ServiceUnavailableMessage => _localization.Get(
        "Chat.ServiceUnavailable.Message",
        EndpointDisplay,
        _localization[FailureReasonKey]);

    /// <summary>Gets the localized label of the button that repeats the check.</summary>
    public string RetryConnectionLabel => _localization["Chat.RetryConnection"];

    /// <summary>
    /// Gets the endpoint shown in the offline banner. The address itself is not a secret and helps
    /// the user spot a wrong port or URL.
    /// </summary>
    private string EndpointDisplay => _availability.LastResult?.Endpoint ?? string.Empty;

    /// <summary>Gets the localization key that describes the last failure.</summary>
    private string FailureReasonKey => _availability.LastResult?.Failure switch
    {
        LlmConnectionFailureKind.Unauthorized => "Chat.ServiceUnavailable.Unauthorized",
        LlmConnectionFailureKind.NotFound => "Chat.ServiceUnavailable.NotFound",
        LlmConnectionFailureKind.Timeout => "Chat.ServiceUnavailable.Timeout",
        LlmConnectionFailureKind.Unexpected => "Chat.ServiceUnavailable.Unexpected",
        _ => "Chat.ServiceUnavailable.NotReachable",
    };

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    private string _input = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SendCommand))]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    private string? _statusMessage;

    [ObservableProperty]
    private AgentConfig? _selectedAgent;

    [ObservableProperty]
    private ChatSession? _activeSession;

    /// <summary>
    /// Starts a new, empty conversation and makes it the active one. The previous conversation is
    /// kept in <see cref="Sessions"/>.
    /// </summary>
    [RelayCommand]
    private void NewSession()
    {
        var session = ChatSession.CreateEmpty(SelectedAgent?.Id);
        Sessions.Add(session);
        ActiveSession = session;
        PersistSessions();
    }

    /// <summary>
    /// Removes a conversation. Deleting the active one activates its neighbour; when the list runs
    /// empty a fresh conversation takes its place, so the page is never without a session.
    /// </summary>
    /// <param name="session">Conversation to remove; ignored when <see langword="null"/>.</param>
    [RelayCommand]
    private void DeleteSession(ChatSession? session)
    {
        if (session is null)
        {
            return;
        }

        var wasActive = ReferenceEquals(session, ActiveSession);
        Sessions.Remove(session);

        if (Sessions.Count == 0)
        {
            Sessions.Add(ChatSession.CreateEmpty(SelectedAgent?.Id));
        }

        if (wasActive)
        {
            ActiveSession = Sessions[^1];
        }

        PersistSessions();
    }

    /// <summary>
    /// Renames a conversation. A manual title stops the automatic title derived from the first user
    /// message. Used by the session list; a blank title is ignored.
    /// </summary>
    /// <param name="session">Conversation to rename.</param>
    /// <param name="title">New title.</param>
    public void RenameSession(ChatSession session, string title)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (string.IsNullOrWhiteSpace(title))
        {
            return;
        }

        session.Title = title.Trim();
        session.HasCustomTitle = true;
        session.Touch();
        PersistSessions();
    }

    /// <summary>Sends the current input and streams the answer into the history.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand(CanExecute = nameof(CanSend))]
    private async Task SendAsync()
    {
        var text = Input.Trim();

        if (text.Length == 0)
        {
            return;
        }

        Input = string.Empty;
        StatusMessage = null;
        IsBusy = true;

        // Held for the whole exchange: switching the session while streaming must not write the
        // running answer into the conversation the user just opened.
        var session = ActiveSession;

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        var history = new List<ChatMessageModel>(Messages.Count + 1);

        foreach (var message in Messages)
        {
            history.Add(message.ToModel());
        }

        var userMessage = new ChatMessageItemViewModel(_localization, _clipboardWriter, ChatRole.User, text);
        Messages.Add(userMessage);
        history.Add(userMessage.ToModel());

        if (session is not null)
        {
            UpdateAutoTitle(session, text);
        }

        var answer = new ChatMessageItemViewModel(_localization, _clipboardWriter, ChatRole.Assistant);
        Messages.Add(answer);

        var builder = new StringBuilder(256);

        try
        {
            await foreach (var fragment in _kernel.StreamAsync(history, SelectedAgent, cancellation.Token))
            {
                builder.Append(fragment);
                answer.Content = builder.ToString();
            }

            // Extract embedded adaptive cards once the stream is complete instead of on every
            // fragment, which would re-parse the whole answer for each token.
            answer.ApplyAdaptiveCards();
        }
        catch (OperationCanceledException)
        {
            StatusMessage = _localization["Chat.Cancelled"];

            if (builder.Length == 0)
            {
                Messages.Remove(answer);
            }
        }
        catch (Exception exception)
        {
            StatusMessage = _localization.Get("Chat.SendFailed", exception.Message);
            Messages.Remove(answer);
        }
        finally
        {
            _cancellation = null;
            cancellation.Dispose();
            IsBusy = false;

            // Only the conversation the message was sent in records the result; a session switch
            // during the stream leaves the newly opened conversation untouched.
            if (session is not null && ReferenceEquals(session, ActiveSession))
            {
                SyncSessionMessages(session);
            }

            PersistSessions();
        }
    }

    private bool CanSend() => !IsBusy && _availability.IsAvailable && !string.IsNullOrWhiteSpace(Input);

    /// <summary>Repeats the reachability check after the service came back.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand(CanExecute = nameof(CanRetryConnection))]
    private async Task RetryConnectionAsync()
    {
        try
        {
            await _availability.RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            // The probe reports transport failures as a result; this only surfaces a programming
            // error in a custom implementation instead of leaving the page silently dead.
            StatusMessage = _localization.Get("Chat.RetryConnectionFailed", exception.Message);
        }
    }

    private bool CanRetryConnection() => !_availability.IsChecking;

    /// <summary>Cancels the running streaming request.</summary>
    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop() => _cancellation?.Cancel();

    private bool CanStop() => IsBusy;

    /// <summary>Removes the messages of the active conversation.</summary>
    [RelayCommand]
    private void Clear()
    {
        Messages.Clear();
        StatusMessage = null;

        if (ActiveSession is not null)
        {
            ActiveSession.Messages.Clear();
        }

        PersistSessions();
    }

    /// <summary>
    /// Mirrors the availability state into the page: the banner appears, the input is disabled and
    /// the send command falls back to "cannot execute".
    /// </summary>
    private void OnAvailabilityChanged(object? sender, LlmAvailabilityChangedEventArgs args)
    {
        OnPropertyChanged(nameof(IsServiceUnavailable));
        OnPropertyChanged(nameof(ServiceUnavailableMessage));
        OnPropertyChanged(nameof(ServiceUnavailableTitle));
        SendCommand.NotifyCanExecuteChanged();
        RetryConnectionCommand.NotifyCanExecuteChanged();
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs args)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(InputPlaceholder));
        OnPropertyChanged(nameof(SendLabel));
        OnPropertyChanged(nameof(StopLabel));
        OnPropertyChanged(nameof(ClearLabel));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(AgentLabel));
        OnPropertyChanged(nameof(AgentPlaceholder));
        OnPropertyChanged(nameof(NoAgentsHint));
        OnPropertyChanged(nameof(ServiceUnavailableTitle));
        OnPropertyChanged(nameof(ServiceUnavailableMessage));
        OnPropertyChanged(nameof(RetryConnectionLabel));

        foreach (var message in Messages)
        {
            message.RefreshLocalizedText();
        }
    }

    private void OnAgentsChanged(object? sender, EventArgs args) => ReloadAgents();

    /// <summary>
    /// Reloads the agent list from the store and keeps the current selection, so a switch
    /// made in the agent editor does not reset the chooser.
    /// </summary>
    private void ReloadAgents()
    {
        var previousId = SelectedAgent?.Id;

        _isReloadingAgents = true;

        try
        {
            Agents.Clear();

            foreach (var agent in _agentStore.Load())
            {
                Agents.Add(agent);
            }

            SelectedAgent = Agents.FirstOrDefault(agent => string.Equals(agent.Id, previousId, StringComparison.Ordinal))
                ?? Agents.FirstOrDefault();
        }
        finally
        {
            _isReloadingAgents = false;
        }
    }

    partial void OnSelectedAgentChanged(AgentConfig? value)
    {
        if (_isReloadingAgents || value is null)
        {
            return;
        }

        // The switch is intentionally announced: it applies to the next message only,
        // the messages already in the history keep the configuration they were sent with.
        StatusMessage = _localization.Get("Chat.AgentSwitched", value.Name);

        if (ActiveSession is not null && !string.Equals(ActiveSession.AgentId, value.Id, StringComparison.Ordinal))
        {
            ActiveSession.AgentId = value.Id;
            PersistSessions();
        }
    }

    /// <summary>
    /// Loads the persisted conversations and restores the last active one. A missing or unreadable
    /// document simply yields a single empty conversation.
    /// </summary>
    private void ReloadSessions()
    {
        var document = _sessionStore.Load();

        Sessions.Clear();

        foreach (var session in document.Sessions)
        {
            Sessions.Add(session);
        }

        var active = Sessions.FirstOrDefault(session => string.Equals(session.Id, document.ActiveSessionId, StringComparison.Ordinal))
            ?? Sessions.FirstOrDefault();

        if (active is null)
        {
            active = ChatSession.CreateEmpty(SelectedAgent?.Id);
            Sessions.Add(active);
            ActiveSession = active;

            // The document did not exist (first start) or held no session.
            PersistSessions();
            return;
        }

        ActiveSession = active;
    }

    /// <summary>
    /// Applies a newly activated conversation: the running stream is aborted, the bubbles are
    /// rebuilt from its messages and the agent it was last used with is selected again.
    /// </summary>
    partial void OnActiveSessionChanged(ChatSession? oldValue, ChatSession? newValue)
    {
        // Stop first, then store what the previous conversation already received.
        _cancellation?.Cancel();

        if (oldValue is not null && !ReferenceEquals(oldValue, newValue))
        {
            SyncSessionMessages(oldValue);
        }

        Messages.Clear();

        foreach (var message in newValue?.Messages ?? [])
        {
            Messages.Add(new ChatMessageItemViewModel(_localization, _clipboardWriter, message.Role, message.Content));
        }

        StatusMessage = null;
        RestoreSessionAgent(newValue);
        PersistSessions();
    }

    /// <summary>Selects the agent a conversation was last used with, without announcing a switch.</summary>
    private void RestoreSessionAgent(ChatSession? session)
    {
        var agentId = session?.AgentId;

        if (string.IsNullOrEmpty(agentId))
        {
            return;
        }

        var agent = Agents.FirstOrDefault(candidate => string.Equals(candidate.Id, agentId, StringComparison.Ordinal));

        if (agent is null)
        {
            return;
        }

        _isReloadingAgents = true;

        try
        {
            SelectedAgent = agent;
        }
        finally
        {
            _isReloadingAgents = false;
        }
    }

    /// <summary>Replaces the stored messages of a conversation with the current bubbles.</summary>
    private void SyncSessionMessages(ChatSession session)
    {
        session.Messages.Clear();

        foreach (var message in Messages)
        {
            session.Messages.Add(message.ToModel());
        }

        session.Touch();
    }

    /// <summary>
    /// Derives the conversation title from its first user message. A title the user set manually
    /// is never overwritten.
    /// </summary>
    private static void UpdateAutoTitle(ChatSession session, string text)
    {
        if (session.HasCustomTitle || session.Messages.Count > 0)
        {
            return;
        }

        var collapsed = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        session.Title = collapsed.Length <= AutoTitleLength
            ? collapsed
            : string.Concat(collapsed.AsSpan(0, AutoTitleLength).TrimEnd(), "…");
    }

    /// <summary>Writes all conversations and the active one to disk; a failure is reported, not thrown.</summary>
    private void PersistSessions()
    {
        var document = new ChatSessionDocument
        {
            ActiveSessionId = ActiveSession?.Id,
            Sessions = [.. Sessions],
        };

        try
        {
            _sessionStore.Save(document);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            StatusMessage = _localization.Get("Chat.SessionSaveFailed", exception.Message);
        }
    }
}
