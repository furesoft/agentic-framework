using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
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
    private readonly IModelCatalogService _catalog;
    private readonly IModelMetadataSource _metadata;
    private readonly IModelProviderCatalog _providers;
    private readonly IChatAttachmentStore? _attachments;
    private readonly IUiThreadDispatcher? _uiDispatcher;
    private readonly IFilePickerService? _filePicker;
    private readonly ISpeechSynthesisService? _speech;
    private readonly IAppSettingsService? _appSettings;
    private readonly IChatCompactionService? _compaction;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private readonly EventHandler _agentsChangedHandler;
    private readonly EventHandler<LlmAvailabilityChangedEventArgs> _availabilityHandler;
    private readonly EventHandler<ModelProviderChangedEventArgs> _providerHandler;

    // The list the view model currently listens to; the tool writes into it from the streaming
    // thread, so the rows are rebuilt through the dispatcher.
    private readonly EventHandler _tasksChangedHandler;
    private TodoList? _taskList;

    private CancellationTokenSource? _cancellation;
    private bool _isReloadingAgents;

    /// <summary>The bubble that is currently read out loud; <see langword="null"/> when silent.</summary>
    private ChatMessageItemViewModel? _speakingMessage;

    /// <summary>Guards the model selection while the chooser is rebuilt from code.</summary>
    private bool _isSyncingModelOption;

    /// <summary>Guards the reasoning selection while the chooser is rebuilt from code.</summary>
    private bool _isSyncingReasoningIndex;

    /// <summary>Guards the tool approval selection while the chooser is rebuilt from code.</summary>
    private bool _isSyncingToolApprovalIndex;

    private IReadOnlyList<ModelCatalogEntry> _availableModels = [];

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
    /// <param name="catalog">Supplies the selectable models for the chooser above the input.</param>
    /// <param name="metadata">
    /// Local snapshot of the public model database. It is refreshed at most once a day and fills
    /// in capabilities, context limits and prices the provider itself does not report.
    /// </param>
    /// <param name="providers">
    /// Supplies the active provider profile, which decides whether the reasoning level reaches the
    /// wire at all (see <see cref="ReasoningEffortPolicy"/>).
    /// </param>
    /// <param name="attachments">
    /// Stores the pictures a message carries. Without a store the page shows no attach button,
    /// because a picture the model cannot reach would only look like it was sent.
    /// </param>
    /// <param name="uiDispatcher">Marshals background writes onto the UI thread.</param>
    /// <param name="filePicker">Picker used by the attach button; without it only dropping works.</param>
    /// <param name="speech">
    /// Reads an answer out loud. Without a usable engine the speaker buttons stay hidden instead of
    /// offering an action that cannot work.
    /// </param>
    /// <param name="appSettings">Supplies the chosen voice, rate, volume and the auto-read switch.</param>
    /// <param name="compaction">
    /// Summarizes the history for <c>/compact</c>. Without it the command reports that compacting is
    /// not available instead of pretending the conversation was shortened.
    /// </param>
    public ChatViewModel(
        ILocalizationService localization,
        ISemanticKernelService kernel,
        IAgentConfigStore agentStore,
        ILlmAvailabilityService availability,
        IChatSessionStore sessionStore,
        IClipboardWriter clipboardWriter,
        IModelCatalogService catalog,
        IModelMetadataSource metadata,
        IModelProviderCatalog providers,
        IChatAttachmentStore? attachments = null,
        IUiThreadDispatcher? uiDispatcher = null,
        IFilePickerService? filePicker = null,
        ISpeechSynthesisService? speech = null,
        IAppSettingsService? appSettings = null,
        IChatCompactionService? compaction = null)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(agentStore);
        ArgumentNullException.ThrowIfNull(availability);
        ArgumentNullException.ThrowIfNull(sessionStore);
        ArgumentNullException.ThrowIfNull(clipboardWriter);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(providers);

        _localization = localization;
        _kernel = kernel;
        _agentStore = agentStore;
        _availability = availability;
        _sessionStore = sessionStore;
        _clipboardWriter = clipboardWriter;
        _catalog = catalog;
        _metadata = metadata;
        _providers = providers;
        _attachments = attachments;
        _uiDispatcher = uiDispatcher;
        _filePicker = filePicker;
        _speech = speech;
        _appSettings = appSettings;
        _compaction = compaction;

        // The localization service keeps culture handlers in a weak-reference list,
        // so a plain lambda/method group would be collected. Holding the delegate here
        // keeps the subscription alive for the lifetime of the view model.
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        _agentsChangedHandler = OnAgentsChanged;
        _agentStore.AgentsChanged += _agentsChangedHandler;

        _availabilityHandler = OnAvailabilityChanged;
        _availability.AvailabilityChanged += _availabilityHandler;

        _providerHandler = OnProviderChanged;
        _providers.Changed += _providerHandler;

        _tasksChangedHandler = OnTasksChanged;

        Messages.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsEmpty));
            UpdateSessionCost();
        };

        Agents.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasAgents));

        // The chips of the next message drive both the visibility of the strip and whether the
        // send button is enabled, so every change has to reach the view.
        PendingAttachments.CollectionChanged += (_, _) => OnPendingAttachmentsChanged();

        Queue.CollectionChanged += (_, _) => OnQueueChanged();

        ReloadAgents();
        ReloadSessions();

        // The provider may be offline; the chooser then keeps the agent default and reports the
        // failure instead of blocking the page.
        _ = LoadModelsAsync();
    }

    /// <summary>Gets the rendered message history.</summary>
    public ObservableCollection<ChatMessageItemViewModel> Messages { get; } = [];

    /// <summary>Gets the agents offered by the switcher.</summary>
    public ObservableCollection<AgentConfig> Agents { get; } = [];

    /// <summary>Gets the known conversations, most recently used last.</summary>
    public ObservableCollection<ChatSessionItemViewModel> SessionItems { get; } = [];

    /// <summary>Gets the models offered above the input.</summary>
    public ObservableCollection<ChatModelOption> ModelOptions { get; } = [];

    /// <summary>
    /// Gets the slash commands that match the current input. The list is empty unless the input
    /// still holds the command name, so typing an argument closes it.
    /// </summary>
    public ObservableCollection<ChatCommandSuggestionViewModel> CommandSuggestions { get; } = [];

    /// <summary>Gets a value indicating whether the command list is shown above the input.</summary>
    public bool HasCommandSuggestions => CommandSuggestions.Count > 0;

    /// <summary>
    /// Gets or sets the highlighted row of the command list. The keyboard moves it; a click selects
    /// the row the same way.
    /// </summary>
    [ObservableProperty]
    private int _selectedCommandIndex;

    /// <summary>Gets the task list of the active conversation, newest state of the last write.</summary>
    public ObservableCollection<TodoItemViewModel> TaskItems { get; } = [];

    /// <summary>Gets a value indicating whether the conversation has a task list.</summary>
    public bool HasTasks => TaskItems.Count > 0;

    /// <summary>Gets the header of the task card, for example <c>Tasks (2/5)</c>.</summary>
    public string TasksHeader => HasTasks
        ? _localization.Get(
            "Tasks.Header",
            TaskItems.Count(item => item.IsCompleted).ToString(System.Globalization.CultureInfo.CurrentCulture),
            TaskItems.Count.ToString(System.Globalization.CultureInfo.CurrentCulture))
        : string.Empty;

    /// <summary>Gets the tooltip of the button that folds the task card.</summary>
    public string ToggleTasksTooltip => _localization[IsTaskListExpanded ? "Tasks.Collapse" : "Tasks.Expand"];

    /// <summary>Gets the chevron shown on the button that folds the task card.</summary>
    public string TasksToggleGlyph => IsTaskListExpanded ? "\u2303" : "\u2304";

    /// <summary>
    /// Gets the captions of the reasoning selector above the input. Index 0 means "the agent
    /// decides"; the concrete levels follow in their enum order, so the index of a level equals
    /// <c>(int)level</c>.
    /// </summary>
    public ObservableCollection<string> ReasoningOptions { get; } = [];

    /// <summary>Gets a value indicating whether at least one agent exists.</summary>
    public bool HasAgents => Agents.Count > 0;

    /// <summary>Gets a value indicating whether the model can be changed right now.</summary>
    public bool CanChangeModel => !IsBusy;

    /// <summary>Gets a value indicating whether the reasoning level can be changed right now.</summary>
    public bool CanChangeReasoning => !IsBusy;

    /// <summary>Gets a value indicating whether the reasoning warning line is visible.</summary>
    public bool HasReasoningWarning => !string.IsNullOrEmpty(ReasoningWarning);

    /// <summary>Gets the localized label in front of the reasoning selector.</summary>
    public string ReasoningLabel => _localization["Reasoning.Label"];

    /// <summary>Gets the localized explanation shown as tooltip of the reasoning selector.</summary>
    public string ReasoningHint => _localization["Reasoning.Hint"];

    /// <summary>Gets the captions of the tool approval selector below the input.</summary>
    public ObservableCollection<string> ToolApprovalLevels { get; } = [];

    /// <summary>Gets a value indicating whether the tool approval level can be changed right now.</summary>
    public bool CanChangeToolApproval => !IsBusy;

    /// <summary>Gets the localized label in front of the tool approval selector.</summary>
    public string ToolApprovalLabel => _localization[ToolApprovalOptions.LabelKey];
    /// <summary>Gets the localized explanation shown as tooltip of the tool approval selector.</summary>
    public string ToolApprovalHint => _localization["ToolApproval.Hint"];

    /// <summary>Gets the files that go with the next message and have not been sent yet.</summary>
    public ObservableCollection<ChatAttachmentDraftViewModel> PendingAttachments { get; } = [];

    /// <summary>Gets a value indicating whether the strip of attached files is shown.</summary>
    public bool HasPendingAttachments => PendingAttachments.Count > 0;

    /// <summary>
    /// Gets the messages the user wrote while the model was still answering. The queue is stored
    /// with the conversation, so switching away and back keeps what is still waiting.
    /// </summary>
    public ObservableCollection<QueuedMessageItemViewModel> Queue { get; } = [];

    /// <summary>Gets a value indicating whether the queue strip above the input is shown.</summary>
    public bool HasQueuedMessages => Queue.Count > 0;

    /// <summary>Gets the header of the queue strip, for example <c>Queue (2)</c>.</summary>
    public string QueueTitle => _localization.Get(
        "Chat.Queue.Title",
        Queue.Count.ToString(System.Globalization.CultureInfo.CurrentCulture));

    /// <summary>Gets the hint that explains when a queued message is sent.</summary>
    public string QueueHint => _localization["Chat.Queue.Hint"];

    /// <summary>
    /// Gets a value indicating whether pictures can reach the model right now: the store must exist
    /// and the chosen model must be able to see them.
    /// </summary>
    public bool CanAttachPictures => _attachments is not null && SelectedModelOption?.SupportsVision == true;

    /// <summary>
    /// Gets a value indicating whether files can be attached right now. Without an attachment
    /// store a picked picture could not reach the model, and a model that cannot see pictures has
    /// no use for them either, so the button stays hidden in both cases.
    /// </summary>
    public bool CanAttachFiles => !IsBusy && CanAttachPictures;

    /// <summary>Gets the localized tooltip of the attach button.</summary>
    public string AttachTooltip => _localization["Chat.Attachment.Attach"];

    /// <summary>Gets the localized title of the file dialog.</summary>
    public string AttachDialogTitle => _localization["Chat.Attachment.DialogTitle"];

    /// <summary>Gets the localized name of the file filter of the dialog.</summary>
    public string AttachFilterName => _localization["Chat.Attachment.Filter"];

    /// <summary>Gets the localized hint under the input that explains how pictures are read.</summary>
    public string AttachmentHint => _localization["Chat.Attachment.Hint"];

    /// <summary>Gets a value indicating whether the hint under the input is shown.</summary>
    public bool HasAttachmentHint => HasPendingAttachments;

    /// <summary>Gets the localized label in front of the model chooser.</summary>
    public string ModelLabel => _localization["Chat.Model.Label"];    /// <summary>Gets the localized placeholder of the model chooser.</summary>
    public string ModelPlaceholder => _localization["Chat.Model.Placeholder"];

    /// <summary>Gets the localized headline of the session list.</summary>
    public string SessionListTitle => _localization["Chat.Session.Title"];

    /// <summary>Gets the localized label of the "new conversation" button.</summary>
    public string NewSessionLabel => _localization["Chat.Session.New"];

    /// <summary>Gets the localized tooltip of the button that shows and hides the session list.</summary>
    public string ToggleSessionListTooltip => _localization["Chat.Session.Toggle"];

    /// <summary>Gets a value indicating whether the history is empty.</summary>
    public bool IsEmpty => Messages.Count == 0;

    /// <summary>
    /// Gets or sets the footer line that sums up the tokens and the estimated cost of the
    /// conversation. <see langword="null"/> while no answer reported any token count.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSessionCost))]
    private string? _sessionCostText;

    /// <summary>
    /// Gets or sets a value indicating whether the rows of the task card are shown. The card
    /// itself stays visible while the conversation has a list, so a collapsed card still reports
    /// how many steps are left.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ToggleTasksTooltip))]
    [NotifyPropertyChangedFor(nameof(TasksToggleGlyph))]
    private bool _isTaskListExpanded = true;

    /// <summary>Gets a value indicating whether the conversation shows a cost summary.</summary>
    public bool HasSessionCost => !string.IsNullOrEmpty(SessionCostText);

    /// <summary>Gets the localized tooltip that marks the shown amount as an estimate.</summary>
    public string SessionCostTooltip => _localization["Chat.Cost.Tooltip"];

    /// <summary>
    /// Returns the reference prices of the model the next request uses, or <see langword="null"/>
    /// when neither the provider nor the local snapshot knows a price for it.
    /// </summary>
    /// <returns>The prices of the model, or <see langword="null"/>.</returns>
    private ModelPricing? ResolveRequestPricing()
    {
        var modelId = ResolveRequestAgent()?.Model;

        if (string.IsNullOrWhiteSpace(modelId))
        {
            return null;
        }

        var entry = _availableModels.FirstOrDefault(
            candidate => string.Equals(candidate.Id, modelId, StringComparison.OrdinalIgnoreCase));

        return entry?.Pricing;
    }

    /// <summary>
    /// Recomputes the conversation summary from the reported token counts. The cost is only shown
    /// when every answer with a reported usage also has an estimate; a single unknown price turns
    /// the line into a token-only sum, so the displayed money never understates the real bill.
    /// </summary>
    private void UpdateSessionCost()
    {
        var promptTokens = 0;
        var completionTokens = 0;
        var cost = 0m;
        var hasCost = true;
        var hasUsage = false;

        foreach (var message in Messages)
        {
            if (message.Usage is not { } usage)
            {
                continue;
            }

            hasUsage = true;
            promptTokens += usage.PromptTokens;
            completionTokens += usage.CompletionTokens;

            if (message.EstimatedCost is { } estimated)
            {
                cost += estimated;
            }
            else
            {
                hasCost = false;
            }
        }

        if (!hasUsage)
        {
            SessionCostText = null;
            return;
        }

        var tokens = ChatTokenUsage.FormatCount(promptTokens + completionTokens);

        SessionCostText = hasCost
            ? _localization.Get("Chat.Cost.SessionWithEstimate", tokens, ChatMessageItemViewModel.FormatCost(cost))
            : _localization.Get("Chat.Cost.SessionTokens", tokens);
    }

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

    [ObservableProperty]
    private ChatModelOption? _selectedModelOption;

    /// <summary>
    /// Selected entry of the reasoning selector: 0 leaves the choice to the agent, every other value
    /// is a <see cref="ReasoningEffortLevel"/>.
    /// </summary>
    [ObservableProperty]
    private int _selectedReasoningIndex;

    /// <summary>
    /// Selected entry of the tool approval selector; the index equals <see cref="ToolApprovalMode"/>,
    /// so <c>0</c> is autopilot and <c>1</c> asks before every call.
    /// </summary>
    [ObservableProperty]
    private int _selectedToolApprovalIndex;

    /// <summary>
    /// Localized explanation shown when the chosen level does not reach the active provider. Empty
    /// while everything is consistent.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReasoningWarning))]
    private string? _reasoningWarning;

    [ObservableProperty]
    private bool _isLoadingModels;

    // Startet eingeklappt: die Liste wird über den Toggle-Button bewusst geöffnet und nimmt dem
    // Chat sonst 240 px Platz weg, was im Tray-Overlay besonders stört.
    [ObservableProperty]
    private bool _isSessionListVisible;

    /// <summary>
    /// Starts a new, empty conversation and makes it the active one. The previous conversation is
    /// kept in <see cref="SessionItems"/>.
    /// </summary>
    [RelayCommand]
    private void NewSession()
    {
        var session = ChatSession.CreateEmpty(SelectedAgent?.Id);
        SessionItems.Add(CreateSessionItem(session));
        ActiveSession = session;
        PersistSessions();
    }

    /// <summary>
    /// Removes a conversation. Deleting the active one activates its neighbour; when the list runs
    /// empty a fresh conversation takes its place, so the page is never without a session.
    /// </summary>
    /// <param name="item">Entry to remove; ignored when <see langword="null"/>.</param>
    [RelayCommand]
    private void DeleteSession(ChatSessionItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var wasActive = ReferenceEquals(item.Session, ActiveSession);
        SessionItems.Remove(item);

        // The pictures of the conversation are copied into the attachment store; without this the
        // files would stay behind after the session itself is gone.
        try
        {
            _attachments?.DeleteSession(item.Session.Id);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        if (SessionItems.Count == 0)
        {
            SessionItems.Add(CreateSessionItem(ChatSession.CreateEmpty(SelectedAgent?.Id)));
        }

        if (wasActive)
        {
            ActiveSession = SessionItems[^1].Session;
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

        SessionItems.FirstOrDefault(item => ReferenceEquals(item.Session, session))?.RefreshDerivedText();
        PersistSessions();
    }

    /// <summary>Shows or hides the session list.</summary>
    [RelayCommand]
    private void ToggleSessionList() => IsSessionListVisible = !IsSessionListVisible;

    /// <summary>Folds and unfolds the rows of the task card.</summary>
    [RelayCommand]
    private void ToggleTaskList() => IsTaskListExpanded = !IsTaskListExpanded;

    /// <summary>
    /// Reacts to a write of the <c>todo_write</c> tool. The tool runs while the answer streams, so
    /// the rows are rebuilt on the UI thread instead of the streaming thread.
    /// </summary>
    /// <param name="sender">The list that changed.</param>
    /// <param name="args">Unused.</param>
    private void OnTasksChanged(object? sender, EventArgs args)
    {
        if (_uiDispatcher is null)
        {
            RebuildTasks();
            return;
        }

        _ = _uiDispatcher.InvokeAsync(() =>
        {
            RebuildTasks();
            return Task.CompletedTask;
        });
    }

    /// <summary>
    /// Rebuilds the visible rows from the list of the active conversation. A row is a snapshot, so
    /// a whole-list write simply replaces all of them.
    /// </summary>
    private void RebuildTasks()
    {
        TaskItems.Clear();

        foreach (var item in _taskList?.Items ?? [])
        {
            TaskItems.Add(new TodoItemViewModel(item, _localization));
        }

        OnPropertyChanged(nameof(HasTasks));
        OnPropertyChanged(nameof(TasksHeader));
    }

    /// <summary>Listens to the list of the newly activated conversation and drops the old one.</summary>
    /// <param name="session">The conversation that takes over.</param>
    private void AttachTaskList(ChatSession? session)
    {
        if (_taskList is not null)
        {
            _taskList.Changed -= _tasksChangedHandler;
        }

        _taskList = session?.Todos;

        if (_taskList is not null)
        {
            _taskList.Changed += _tasksChangedHandler;
        }

        RebuildTasks();
    }

    /// <summary>Opens the file dialog and attaches what the user picked.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand(CanExecute = nameof(CanAttachFiles))]
    private async Task AttachFilesAsync()
    {
        if (_filePicker is null || _attachments is null)
        {
            return;
        }

        IReadOnlyList<string> picked;

        try
        {
            picked = await _filePicker
                .PickOpenFilesAsync(
                    AttachDialogTitle,
                    AttachFilterName,
                    ChatAttachmentComposer.SupportedPatterns)
                .ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException)
        {
            StatusMessage = _localization.Get("Chat.Attachment.PickFailed", exception.Message);
            return;
        }

        AddAttachedFiles(picked);
    }

    /// <summary>
    /// Adds files to the next message. Files that cannot be sent - unknown type, missing or too
    /// large - are reported once and left out, so one bad file does not block the rest.
    /// </summary>
    /// <param name="paths">Absolute paths of the files to attach.</param>
    /// <returns>The number of files that were attached.</returns>
    public int AddAttachedFiles(IEnumerable<string>? paths)
    {
        var candidates = paths?.ToList() ?? [];

        if (candidates.Count == 0)
        {
            return 0;
        }

        // Text files only cost tokens; a picture needs a model that can actually see it.
        if (!CanAttachPictures)
        {
            candidates.RemoveAll(path => ChatAttachmentComposer.Classify(path) == ChatDraftKind.Image);

            if (candidates.Count == 0)
            {
                StatusMessage = _localization["Chat.Attachment.ModelNoVision"];
                return 0;
            }
        }

        var plan = ChatAttachmentComposer.Prepare(candidates, PendingAttachments.Count);

        foreach (var draft in plan.Accepted)
        {
            PendingAttachments.Add(new ChatAttachmentDraftViewModel(draft, _localization, RemoveAttachment));
        }

        ReportAttachmentPlan(plan);
        return plan.Accepted.Count;
    }

    /// <summary>
    /// Attaches a picture that was pasted from the clipboard. It has no path of its own, so the
    /// bytes are kept until the message is sent.
    /// </summary>
    /// <param name="data">The picture bytes.</param>
    /// <param name="fileName">Name to store the picture under.</param>
    /// <returns><see langword="true"/> when the picture was attached.</returns>
    public bool AddPastedImage(byte[]? data, string? fileName)
    {
        if (data is null or { Length: 0 })
        {
            return false;
        }

        if (!CanAttachPictures)
        {
            StatusMessage = _localization["Chat.Attachment.ModelNoVision"];
            return false;
        }

        if (PendingAttachments.Count >= ChatAttachmentComposer.MaxAttachments)
        {
            StatusMessage = _localization.Get(
                "Chat.Attachment.Limit",
                ChatAttachmentComposer.MaxAttachments.ToString(System.Globalization.CultureInfo.CurrentCulture));
            return false;
        }

        if (data.Length > ChatAttachmentComposer.MaxImageBytes)
        {
            StatusMessage = _localization.Get("Chat.Attachment.TooLarge", fileName ?? string.Empty);
            return false;
        }

        var name = string.IsNullOrWhiteSpace(fileName) ? "image.png" : fileName;
        PendingAttachments.Add(new ChatAttachmentDraftViewModel(data, name, _localization, RemoveAttachment));
        return true;
    }

    /// <summary>Detaches a file from the next message.</summary>
    /// <param name="item">The chip to remove.</param>
    private void RemoveAttachment(ChatAttachmentDraftViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        PendingAttachments.Remove(item);
    }

    /// <summary>Drops all chips, for example after they were sent.</summary>
    private void ClearPendingAttachments() => PendingAttachments.Clear();

    /// <summary>Reports the files that could not be attached.</summary>
    /// <param name="plan">Result of <see cref="ChatAttachmentComposer.Prepare"/>.</param>
    private void ReportAttachmentPlan(ChatAttachmentPlan plan)
    {
        if (plan.Rejected.Count > 0)
        {
            StatusMessage = _localization.Get(
                "Chat.Attachment.Rejected",
                string.Join(", ", plan.Rejected.Select(Path.GetFileName)));
            return;
        }

        if (plan.LimitReached)
        {
            StatusMessage = _localization.Get(
                "Chat.Attachment.Limit",
                ChatAttachmentComposer.MaxAttachments.ToString(System.Globalization.CultureInfo.CurrentCulture));
        }
    }

    /// <summary>Announces a change of the attachment strip to the view.</summary>
    private void OnPendingAttachmentsChanged()
    {
        OnPropertyChanged(nameof(HasPendingAttachments));
        OnPropertyChanged(nameof(HasAttachmentHint));
        SendCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Announces a change of the queue to the view.</summary>
    private void OnQueueChanged()
    {
        OnPropertyChanged(nameof(HasQueuedMessages));
        OnPropertyChanged(nameof(QueueTitle));
    }

    /// <summary>Rebuilds the queue strip from a conversation and refreshes its ordering labels.</summary>
    /// <param name="session">Conversation whose queue is shown, or <see langword="null"/>.</param>
    private void RebuildQueue(ChatSession? session)
    {
        Queue.Clear();

        foreach (var message in session?.PendingMessages ?? [])
        {
            Queue.Add(CreateQueueItem(message));
        }

        UpdateQueuePositions();
    }

    /// <summary>Wraps one stored queue entry for the view.</summary>
    private QueuedMessageItemViewModel CreateQueueItem(QueuedChatMessage message) =>
        new(message, _localization, RemoveQueuedMessage, MoveQueuedMessage);

    /// <summary>Keeps the position labels and the move buttons in line with the current order.</summary>
    private void UpdateQueuePositions()
    {
        for (var index = 0; index < Queue.Count; index++)
        {
            var item = Queue[index];
            item.SetPosition(index);
            item.CanMoveUp = index > 0;
            item.CanMoveDown = index < Queue.Count - 1;
        }
    }

    /// <summary>
    /// Queues the current input instead of cancelling the answer that is still streaming. The text
    /// is sent automatically once the running exchange is done.
    /// </summary>
    private void EnqueueCurrentInput()
    {
        var text = Input.Trim();

        if (text.Length == 0)
        {
            return;
        }

        Input = string.Empty;
        AddQueuedMessage(text);
    }

    /// <summary>Appends a message to the queue of the active conversation.</summary>
    /// <param name="text">The text to queue.</param>
    private void AddQueuedMessage(string text)
    {
        var session = ActiveSession;

        if (session is null)
        {
            return;
        }

        var entry = ChatMessageQueue.Enqueue(session.PendingMessages, text);

        if (entry is null)
        {
            return;
        }

        Queue.Add(CreateQueueItem(entry));
        UpdateQueuePositions();
        session.Touch();
        PersistSessions();
    }

    /// <summary>Takes the next queued message off the queue of the active conversation.</summary>
    /// <returns>The text to send, or <see langword="null"/> when nothing is waiting.</returns>
    private string? DequeueNextQueuedMessage()
    {
        var session = ActiveSession;

        if (session is null)
        {
            return null;
        }

        var entry = ChatMessageQueue.Dequeue(session.PendingMessages);

        if (entry is null)
        {
            return null;
        }

        var item = Queue.FirstOrDefault(candidate => string.Equals(candidate.Id, entry.Id, StringComparison.Ordinal));

        if (item is not null)
        {
            Queue.Remove(item);
        }

        UpdateQueuePositions();
        session.Touch();
        PersistSessions();
        return entry.Text;
    }

    /// <summary>Drops one entry the user removed from the strip.</summary>
    /// <param name="item">The entry to drop.</param>
    private void RemoveQueuedMessage(QueuedMessageItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var items = ActiveSession?.PendingMessages;

        if (items is not null)
        {
            ChatMessageQueue.Remove(items, item.Id);
        }

        Queue.Remove(item);
        UpdateQueuePositions();
        PersistSessions();
    }

    /// <summary>Moves one entry of the strip, so the order of the waiting messages can be changed.</summary>
    /// <param name="item">The entry to move.</param>
    /// <param name="offset">-1 for towards the front, +1 for towards the end.</param>
    private void MoveQueuedMessage(QueuedMessageItemViewModel item, int offset)
    {
        ArgumentNullException.ThrowIfNull(item);

        var items = ActiveSession?.PendingMessages;

        if (items is null || !ChatMessageQueue.Move(items, item.Id, offset))
        {
            return;
        }

        RebuildQueue(ActiveSession);
        PersistSessions();
    }

    /// <summary>
    /// Stores the pictures of the pending files so the model can reach them, and reads the text
    /// files so their content travels with the message.
    /// </summary>
    /// <param name="drafts">The chips that are about to be sent.</param>
    /// <param name="session">The conversation the message belongs to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The stored pictures and the text of the text files.</returns>
    private async Task<PreparedAttachments> PrepareAttachmentsAsync(
        IReadOnlyList<ChatAttachmentDraftViewModel> drafts,
        ChatSession? session,
        CancellationToken cancellationToken)
    {
        if (drafts.Count == 0 || _attachments is null || session is null)
        {
            return PreparedAttachments.Empty;
        }

        var images = new List<ChatMessageImage>(drafts.Count);
        var textDrafts = new List<ChatAttachmentDraft>(drafts.Count);

        foreach (var draft in drafts)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (draft.Kind == ChatDraftKind.Text)
            {
                if (draft.Draft is { } source)
                {
                    textDrafts.Add(source);
                }

                continue;
            }

            var data = await draft.ReadBytesAsync(cancellationToken).ConfigureAwait(true);

            if (data is null or { Length: 0 })
            {
                continue;
            }

            await using var stream = new MemoryStream(data, writable: false);

            var attachment = await _attachments
                .SaveAsync(
                    stream,
                    draft.FileName,
                    ChatAttachmentComposer.MimeTypeFor(draft.FileName),
                    ChatAttachmentKind.Image,
                    session.Id,
                    cancellationToken)
                .ConfigureAwait(true);

            if (attachment is null)
            {
                continue;
            }

            images.Add(new ChatMessageImage(attachment, _attachments.GetFullPath(attachment)));
        }

        var text = textDrafts.Count == 0
            ? null
            : await ChatAttachmentComposer
                .ComposeTextAsync(
                    textDrafts,
                    _localization["Chat.Attachment.TextHeader"],
                    cancellationToken)
                .ConfigureAwait(true);

        return new PreparedAttachments(images, text);
    }

    /// <summary>What a send carries besides the typed text.</summary>
    /// <param name="Images">Pictures that were stored for the message.</param>
    /// <param name="Text">Text of the attached text files, or <see langword="null"/>.</param>
    private sealed record PreparedAttachments(
        IReadOnlyList<ChatMessageImage> Images,
        string? Text)
    {
        /// <summary>Gets an empty result.</summary>
        public static PreparedAttachments Empty { get; } = new([], null);
    }

    /// <summary>
    /// Rebuilds the command list from the current input. Every keystroke ends up here, so the list
    /// follows the typing; the view only binds it.
    /// </summary>
    private void RefreshCommandSuggestions()
    {
        CommandSuggestions.Clear();

        foreach (var descriptor in ChatCommandCatalog.Filter(Input))
        {
            CommandSuggestions.Add(new ChatCommandSuggestionViewModel(descriptor, _localization));
        }

        SelectedCommandIndex = CommandSuggestions.Count > 0 ? 0 : -1;
        OnPropertyChanged(nameof(HasCommandSuggestions));
    }

    /// <summary>Moves the highlight through the command list, wrapping at both ends.</summary>
    /// <param name="delta">Negative to move up, positive to move down.</param>
    public void MoveCommandSelection(int delta)
    {
        if (CommandSuggestions.Count == 0)
        {
            return;
        }

        var index = SelectedCommandIndex + delta;

        if (index < 0)
        {
            index = CommandSuggestions.Count - 1;
        }
        else if (index >= CommandSuggestions.Count)
        {
            index = 0;
        }

        SelectedCommandIndex = index;
    }

    /// <summary>
    /// Writes the highlighted command into the input. A command with a value gets a trailing space,
    /// so the user can keep typing the value directly.
    /// </summary>
    public void AcceptCommandSuggestion()
    {
        if (SelectedCommandIndex < 0 || SelectedCommandIndex >= CommandSuggestions.Count)
        {
            return;
        }

        var suggestion = CommandSuggestions[SelectedCommandIndex];
        Input = suggestion.Descriptor.TakesArgument
            ? suggestion.CommandName + " "
            : suggestion.CommandName;
    }

    /// <summary>Closes the command list without touching the input.</summary>
    public void DismissCommandSuggestions()
    {
        if (CommandSuggestions.Count == 0)
        {
            return;
        }

        CommandSuggestions.Clear();
        SelectedCommandIndex = -1;
        OnPropertyChanged(nameof(HasCommandSuggestions));
    }

    /// <summary>
    /// Runs a parsed slash command. Commands are local actions: nothing here is sent to the model
    /// except the summarizing request of <c>/compact</c>.
    /// </summary>
    /// <param name="invocation">The command read from the input.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task ExecuteCommandAsync(ChatCommandInvocation invocation)
    {
        switch (invocation.Name)
        {
            case "new":
                NewSession();
                StatusMessage = _localization["Chat.Command.New.Done"];
                break;

            case "clear":
                Clear();
                StatusMessage = _localization["Chat.Command.Clear.Done"];
                break;

            case "help":
                StatusMessage = _localization.Get(
                    "Chat.Command.Help.Text",
                    string.Join(" · ", ChatCommandCatalog.All.Select(command => _localization[command.UsageKey])));
                break;

            case "model":
                SwitchModel(invocation.Argument);
                break;

            case "agent":
                SwitchAgent(invocation.Argument);
                break;

            case "compact":
                await CompactAsync().ConfigureAwait(true);
                break;

            default:
                // A descriptor without a handler is a programming error; telling the user is still
                // better than silently doing nothing.
                StatusMessage = _localization.Get("Chat.Command.Unknown", "/" + invocation.Name);
                break;
        }
    }

    /// <summary>
    /// Switches the model of the conversation. Without a value the command lists the offered models,
    /// because a picker would need a dialog the chat page does not own.
    /// </summary>
    /// <param name="argument">Model id or a part of its caption.</param>
    private void SwitchModel(string argument)
    {
        var choices = ModelOptions.Where(option => option.ModelId is not null).ToList();

        if (argument.Length == 0)
        {
            StatusMessage = _localization.Get(
                "Chat.Command.Model.Choices",
                string.Join(", ", choices.Select(static option => option.ModelId)));
            return;
        }

        var match = choices.FirstOrDefault(option =>
                string.Equals(option.ModelId, argument, StringComparison.OrdinalIgnoreCase))
            ?? choices.FirstOrDefault(option =>
                option.ModelId!.Contains(argument, StringComparison.OrdinalIgnoreCase))
            ?? choices.FirstOrDefault(option =>
                option.Caption.Contains(argument, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            StatusMessage = _localization.Get("Chat.Command.Model.NotFound", argument);
            return;
        }

        SelectedModelOption = match;
        StatusMessage = _localization.Get("Chat.Command.Model.Done", match.Caption);
    }

    /// <summary>
    /// Switches the agent of the conversation. Without a value the command lists the known agents.
    /// </summary>
    /// <param name="argument">Agent name, a part of it, or its id.</param>
    private void SwitchAgent(string argument)
    {
        if (argument.Length == 0)
        {
            StatusMessage = _localization.Get(
                "Chat.Command.Agent.Choices",
                string.Join(", ", Agents.Select(static agent => agent.Name)));
            return;
        }

        var match = Agents.FirstOrDefault(agent => string.Equals(agent.Name, argument, StringComparison.OrdinalIgnoreCase))
            ?? Agents.FirstOrDefault(agent => agent.Name.Contains(argument, StringComparison.OrdinalIgnoreCase))
            ?? Agents.FirstOrDefault(agent => string.Equals(agent.Id, argument, StringComparison.Ordinal));

        if (match is null)
        {
            StatusMessage = _localization.Get("Chat.Command.Agent.NotFound", argument);
            return;
        }

        SelectedAgent = match;
        StatusMessage = _localization.Get("Chat.Command.Agent.Done", match.Name);
    }

    /// <summary>
    /// Replaces the history of the active conversation with a model-written summary. The history is
    /// only touched after the model answered, so a failed - or cancelled - request leaves the
    /// conversation exactly as it was.
    /// </summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task CompactAsync()
    {
        var session = ActiveSession;

        if (session is null)
        {
            return;
        }

        if (_compaction is null || !_availability.IsAvailable)
        {
            StatusMessage = _localization["Chat.Command.Compact.Unavailable"];
            return;
        }

        var history = Messages.Select(static message => message.ToModel()).ToList();

        if (history.Count < 2)
        {
            StatusMessage = _localization["Chat.Command.Compact.Nothing"];
            return;
        }

        StatusMessage = _localization["Chat.Command.Compact.Running"];
        IsBusy = true;

        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        try
        {
            var result = await _compaction
                .CompactAsync(
                    history,
                    SelectedAgent,
                    _localization["Chat.Command.Compact.Instruction"],
                    cancellation.Token)
                .ConfigureAwait(true);

            if (result is null)
            {
                StatusMessage = _localization["Chat.Command.Compact.Failed"];
                return;
            }

            Messages.Clear();
            Messages.Add(TrackSpeech(new ChatMessageItemViewModel(
                _localization,
                _clipboardWriter,
                ChatRole.Assistant,
                result.Summary)));

            SyncSessionMessages(session);
            PersistSessions();

            StatusMessage = _localization.Get("Chat.Command.Compact.Done", result.ReplacedMessageCount);
        }
        catch (OperationCanceledException)
        {
            StatusMessage = _localization["Chat.Command.Compact.Failed"];
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            StatusMessage = _localization.Get("Chat.Command.Compact.FailedReason", exception.Message);
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
        }
    }

    /// <summary>Sends the current input and streams the answer into the history.</summary>
    /// <remarks>
    /// While an answer is still streaming the message is not sent but queued, and the queue is
    /// drained one message after another once the running exchange finishes. A cancellation keeps
    /// the rest of the queue, because stopping one answer is not a reason to drop the others.
    /// </remarks>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand(CanExecute = nameof(CanSend))]
    private async Task SendAsync()
    {
        var text = Input.Trim();
        var isCommand = text.Length > 1 && text[0] == '/';

        if (IsBusy)
        {
            if (isCommand)
            {
                // A command that switches the session or rewrites the history cannot wait in the
                // queue: it would run against a conversation the user no longer sees.
                StatusMessage = _localization["Chat.Command.Busy"];
                return;
            }

            EnqueueCurrentInput();
            return;
        }

        if (isCommand)
        {
            Input = string.Empty;
            DismissCommandSuggestions();

            if (ChatCommandCatalog.TryParse(text, out var invocation) && invocation is not null)
            {
                await ExecuteCommandAsync(invocation).ConfigureAwait(true);
            }
            else
            {
                // An unknown command is reported instead of being sent as a prompt: the user meant
                // a command, and sending it would only waste a request.
                StatusMessage = _localization.Get("Chat.Command.Unknown", FirstToken(text));
            }

            return;
        }

        if (text.Length == 0 && PendingAttachments.Count == 0)
        {
            return;
        }

        Input = string.Empty;

        // A new request ends whatever is still being read out loud.
        _ = StopSpeakingAsync();

        var drafts = PendingAttachments.ToList();
        ClearPendingAttachments();

        if (!await RunExchangeAsync(text, drafts).ConfigureAwait(true))
        {
            return;
        }

        while (!IsBusy && _availability.IsAvailable)
        {
            var next = DequeueNextQueuedMessage();

            if (next is null)
            {
                break;
            }

            if (!await RunExchangeAsync(next, []).ConfigureAwait(true))
            {
                break;
            }
        }
    }

    /// <summary>
    /// Sends one message and streams its answer into the history of the conversation that is active
    /// when the exchange starts.
    /// </summary>
    /// <param name="text">The text of the message.</param>
    /// <param name="drafts">The files that go with the message.</param>
    /// <returns>
    /// <see langword="true"/> when the answer completed; <see langword="false"/> when the exchange
    /// was cancelled or failed, which also ends the draining of the queue.
    /// </returns>
    private async Task<bool> RunExchangeAsync(string text, IReadOnlyList<ChatAttachmentDraftViewModel> drafts)
    {
        StatusMessage = null;
        IsBusy = true;

        // Held for the whole exchange: switching the session while streaming must not write the
        // running answer into the conversation the user just opened.
        var session = ActiveSession;

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        PreparedAttachments prepared;

        try
        {
            prepared = await PrepareAttachmentsAsync(drafts, session, cancellation.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // The user cancelled or switched the session right away; nothing was sent.
            _cancellation = null;
            cancellation.Dispose();
            IsBusy = false;
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusMessage = _localization.Get("Chat.Attachment.PrepareFailed", exception.Message);
            _cancellation = null;
            cancellation.Dispose();
            IsBusy = false;
            return false;
        }

        var completed = false;

        var history = new List<ChatMessageModel>(Messages.Count + 1);

        foreach (var message in Messages)
        {
            history.Add(message.ToModel());
        }

        var userMessage = TrackSpeech(new ChatMessageItemViewModel(
            _localization,
            _clipboardWriter,
            ChatRole.User,
            text,
            attachedText: prepared.Text,
            attachedFileNames: drafts.Select(static draft => draft.FileName).ToList()));

        foreach (var image in prepared.Images)
        {
            userMessage.AddImage(image.Attachment, image.FullPath);
        }

        Messages.Add(userMessage);
        history.Add(userMessage.ToModel());

        if (session is not null && text.Length > 0)
        {
            UpdateAutoTitle(session, text);
        }

        var answer = TrackSpeech(new ChatMessageItemViewModel(_localization, _clipboardWriter, ChatRole.Assistant));
        answer.IsStreaming = true;
        Messages.Add(answer);

        // The rotating status line is purely decorative: it tells the user that something is still
        // happening without pretending to be real progress. It stops with the first answer fragment.
        var statusCancellation = new CancellationTokenSource();
        using var statusLink = CancellationTokenSource.CreateLinkedTokenSource(statusCancellation.Token, cancellation.Token);
        _ = RunStatusLoopAsync(answer, new ChatStatusRotator(), statusLink.Token);

        // Measured from the first reasoning fragment to the first answer fragment, so the header
        // reports how long the model actually thought.
        var reasoningStopwatch = new Stopwatch();
        var hasReasoning = false;

        // A model the catalog knows not to think must not show a reasoning block, even when a
        // gateway echoes such a field. Unknown models keep showing whatever arrives.
        var acceptsReasoning = AcceptsReasoningOutput();

        // Summed over the whole stream; a provider that reports nothing leaves both at null and
        // the bubble shows no cost line at all.
        ChatTokenUsage? usage = null;
        var pricing = ResolveRequestPricing();

        // Tools may return pictures (a screenshot); the kernel hands them to this sink because the
        // model only ever reads them and would otherwise answer with a bare "done".
        var toolImages = new List<ToolImage>();

        // The kernel reports tool calls from the streaming thread while the bubble already exists,
        // so each event is applied on the UI thread. The bubble is optional here because a session
        // switch aborts the stream and must not throw into the producer.
        void ObserveTool(ToolActivity activity)
        {
            if (_uiDispatcher is null)
            {
                answer.ApplyToolActivity(activity);
                return;
            }

            _ = _uiDispatcher.InvokeAsync(() =>
            {
                answer.ApplyToolActivity(activity);
                return Task.CompletedTask;
            });
        }

        void ObserveSubagent(SubagentRunUpdate update)
        {
            void ApplyUpdate()
            {
                if (!Messages.Contains(answer))
                {
                    return;
                }

                answer.ApplySubagentRunUpdate(update);

                if (session is not null && ReferenceEquals(session, ActiveSession))
                {
                    SyncSessionMessages(session);
                    PersistSessions();
                }
            }

            if (_uiDispatcher is null)
            {
                ApplyUpdate();
                return;
            }

            _ = _uiDispatcher.InvokeAsync(() =>
            {
                ApplyUpdate();
                return Task.CompletedTask;
            });
        }

        try
        {
            var requestAgent = ResolveRequestAgent();
            using var subagentScope = SubagentRunScope.Begin(
                requestAgent?.MaxSubagentsPerAnswer ?? 5,
                ObserveSubagent);

            await foreach (var fragment in _kernel.StreamAsync(
                history,
                requestAgent,
                cancellation.Token,
                CreateToolApprovalContext(),
                todoList: ActiveSession?.Todos,
                toolImages: toolImages,
                toolObserver: ObserveTool))
            {
                if (fragment.Usage is { } reportedUsage)
                {
                    // Providers report the usage of the whole request with the last chunk, so the
                    // counter only ever grows by one block per answer.
                    usage = ChatTokenUsage.Add(usage, reportedUsage);
                    continue;
                }

                if (acceptsReasoning && !string.IsNullOrEmpty(fragment.Reasoning))
                {
                    if (!hasReasoning)
                    {
                        hasReasoning = true;
                        reasoningStopwatch.Start();
                    }

                    answer.AppendReasoning(fragment.Reasoning);
                    continue;
                }

                if (reasoningStopwatch.IsRunning)
                {
                    // The first answer fragment ends the thinking phase: measure it and fold the
                    // block away right here instead of waiting for the whole answer to finish.
                    reasoningStopwatch.Stop();
                    answer.CompleteReasoning(reasoningStopwatch.Elapsed);
                }

                answer.AppendContent(fragment.Text);

                // The first real text ends the wait; a joke next to an answer that is already
                // arriving would only clutter the bubble.
                answer.StatusText = null;
            }

            // Extract embedded adaptive cards once the stream is complete instead of on every
            // fragment, which would re-parse the whole answer for each token.
            answer.CommitStreamingContent();
            answer.ApplyAdaptiveCards();

            // The price is estimated from the numbers the provider reported and the reference
            // price of the chosen model. Either side missing keeps the cost hidden.
            answer.SetUsage(usage, usage?.EstimateCost(pricing));

            await AttachToolImagesAsync(answer, toolImages, session, cancellation.Token).ConfigureAwait(true);

            completed = true;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = _localization["Chat.Cancelled"];
            answer.CommitStreamingContent();

            if (answer.Content.Length == 0 && !hasReasoning)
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
            answer.IsStreaming = false;
            answer.StatusText = null;

            statusCancellation.Cancel();
            statusCancellation.Dispose();

            if (hasReasoning && !answer.IsReasoningComplete)
            {
                // Only for a stream that ended without any answer text — otherwise the block was
                // already folded when the first fragment arrived.
                answer.CompleteReasoning(reasoningStopwatch.Elapsed);
            }

            _cancellation = null;
            cancellation.Dispose();
            IsBusy = false;
            UpdateSessionCost();

            // Auto-read starts only after the stream is complete, never while the answer still grows.
            if (completed)
            {
                MaybeAutoRead(answer, session);
            }

            // Only the conversation the message was sent in records the result; a session switch
            // during the stream leaves the newly opened conversation untouched.
            if (session is not null && ReferenceEquals(session, ActiveSession))
            {
                SyncSessionMessages(session);
            }

            PersistSessions();
        }

        return completed;
    }

    /// <summary>
    /// Wires a new bubble to the speech engine: answers get a speaker button, everything else never
    /// shows one. The bubble stays free of the service, which keeps it unit-testable.
    /// </summary>
    /// <param name="message">The bubble to wire up.</param>
    /// <returns>The same instance, so calls can be nested into a constructor.</returns>
    private ChatMessageItemViewModel TrackSpeech(ChatMessageItemViewModel message)
    {
        if (message.IsAssistant && _speech is { IsAvailable: true })
        {
            message.CanSpeak = true;
            message.SpeechHandler = ToggleSpeechAsync;
        }

        return message;
    }

    /// <summary>Starts or stops reading one answer out loud.</summary>
    /// <param name="message">The bubble the user pressed.</param>
    /// <returns>A task that completes when the utterance ended or was stopped.</returns>
    private async Task ToggleSpeechAsync(ChatMessageItemViewModel message)
    {
        if (_speech is null || !_speech.IsAvailable)
        {
            return;
        }

        if (ReferenceEquals(_speakingMessage, message) && message.IsSpeaking)
        {
            await StopSpeakingAsync().ConfigureAwait(true);
            return;
        }

        await StopSpeakingAsync().ConfigureAwait(true);

        var text = SpeechTextFormatter.ToSpeechText(message.MarkdownContent);

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        _speakingMessage = message;
        message.IsSpeaking = true;

        try
        {
            await _speech.SpeakAsync(text, CreateSpeechOptions()).ConfigureAwait(true);
        }
        catch (Exception)
        {
            // The service reports engine problems itself; a silent button is the honest result.
        }
        finally
        {
            message.IsSpeaking = false;

            if (ReferenceEquals(_speakingMessage, message))
            {
                _speakingMessage = null;
            }
        }
    }

    /// <summary>Stops the running utterance, if any, and clears its state.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task StopSpeakingAsync()
    {
        var speaking = _speakingMessage;
        _speakingMessage = null;

        if (speaking is not null)
        {
            speaking.IsSpeaking = false;
        }

        if (_speech is not null)
        {
            await _speech.StopAsync().ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Shows a rotating, purely decorative status line while the answer is still being prepared.
    /// </summary>
    /// <remarks>
    /// The first line appears only after <see cref="ChatStatusPhrases.FirstDelay"/> so a quick reply
    /// never flickers, and the loop gives way to the reasoning header while the model thinks. The
    /// texts are resolved per tick, so a culture switch mid-run changes the language of the next line.
    /// </remarks>
    /// <param name="answer">The bubble waiting for its first fragment.</param>
    /// <param name="rotation">Rotation that picks the phrases without repeating one within a cycle.</param>
    /// <param name="cancellationToken">Cancelled when the exchange ends, is stopped or switches session.</param>
    /// <returns>A task that ends with the wait.</returns>
    private async Task RunStatusLoopAsync(
        ChatMessageItemViewModel answer,
        ChatStatusRotator rotation,
        CancellationToken cancellationToken)
    {
        try
        {
            for (var index = 0; !cancellationToken.IsCancellationRequested; index++)
            {
                await Task.Delay(ChatStatusPhrases.DelayFor(index), cancellationToken).ConfigureAwait(true);

                // The reasoning block already tells the user what is going on; a joke next to it
                // would only compete with the honest "still thinking" header.
                if (!answer.IsStreaming || answer.HasReasoning || answer.Content.Length > 0)
                {
                    return;
                }

                var kind = answer.IsToolRunning ? ChatStatusKind.Tool : ChatStatusKind.Waiting;
                answer.StatusText = _localization[rotation.Next(kind)];
            }
        }
        catch (OperationCanceledException)
        {
            // The exchange ended or the user stopped it; nothing to clean up here.
        }
        finally
        {
            answer.StatusText = null;
        }
    }

    /// <summary>Reads a finished answer automatically when the user asked for it.</summary>
    /// <param name="answer">The bubble that just finished streaming.</param>
    /// <param name="session">The conversation the exchange ran in.</param>
    private void MaybeAutoRead(ChatMessageItemViewModel answer, ChatSession? session)
    {
        if (_speech is not { IsAvailable: true }
            || _appSettings is null
            || !_appSettings.Current.AutoReadAnswers
            || !ReferenceEquals(session, ActiveSession))
        {
            return;
        }

        // Fire and forget: reading must never delay the page, and the state is tracked inside.
        _ = ToggleSpeechAsync(answer);
    }

    /// <summary>Builds the options of the current settings for one utterance.</summary>
    /// <returns>The configured voice, rate and volume.</returns>
    private SpeechSynthesisOptions CreateSpeechOptions()
    {
        if (_appSettings is null)
        {
            return SpeechSynthesisOptions.Default;
        }

        var settings = _appSettings.Current;

        return new SpeechSynthesisOptions(
            string.IsNullOrWhiteSpace(settings.SpeechVoiceId) ? null : settings.SpeechVoiceId,
            settings.SpeechRate,
            settings.SpeechVolume);
    }

    private bool CanSend() =>
        _availability.IsAvailable
        && (!string.IsNullOrWhiteSpace(Input) || PendingAttachments.Count > 0);

    /// <summary>
    /// Stores the images a tool returned and shows them in the answer bubble, so a screenshot
    /// becomes visible instead of existing only for the model.
    /// </summary>
    /// <param name="target">The bubble of the answer.</param>
    /// <param name="images">The images the tools of this request returned.</param>
    /// <param name="session">The conversation the answer belongs to.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task AttachToolImagesAsync(
        ChatMessageItemViewModel target,
        IReadOnlyList<ToolImage> images,
        ChatSession? session,
        CancellationToken cancellationToken)
    {
        if (images.Count == 0 || _attachments is null || session is null)
        {
            return;
        }

        foreach (var image in images)
        {
            await using var stream = new MemoryStream(image.Data, writable: false);

            var attachment = await _attachments
                .SaveAsync(
                    stream,
                    image.FileName ?? "image.png",
                    image.MimeType,
                    ChatAttachmentKind.Image,
                    session.Id,
                    cancellationToken)
                .ConfigureAwait(true);

            if (attachment is null)
            {
                // A lost attachment must not lose the answer; the text already stands.
                continue;
            }

            target.AddImage(attachment, _attachments.GetFullPath(attachment));
        }
    }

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
    private void Stop()
    {
        _cancellation?.Cancel();

        // Stopping the answer also silences it.
        _ = StopSpeakingAsync();
    }

    private bool CanStop() => IsBusy;

    /// <summary>Removes the messages of the active conversation.</summary>
    [RelayCommand]
    private void Clear()
    {
        _ = StopSpeakingAsync();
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
    /// the send command falls back to "cannot execute". The state is also published from worker
    /// threads (startup check, automations), so the refresh has to run on the UI thread.
    /// </summary>
    private void OnAvailabilityChanged(object? sender, LlmAvailabilityChangedEventArgs args)
    {
        if (!Avalonia.Threading.Dispatcher.UIThread.CheckAccess())
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(ApplyAvailabilityState);
            return;
        }

        ApplyAvailabilityState();
    }

    private void ApplyAvailabilityState()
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
        OnPropertyChanged(nameof(ModelLabel));
        OnPropertyChanged(nameof(ModelPlaceholder));
        OnPropertyChanged(nameof(ReasoningLabel));
        OnPropertyChanged(nameof(ReasoningHint));
        OnPropertyChanged(nameof(ToolApprovalLabel));
        OnPropertyChanged(nameof(ToolApprovalHint));
        OnPropertyChanged(nameof(SessionListTitle));
        OnPropertyChanged(nameof(NewSessionLabel));
        OnPropertyChanged(nameof(ToggleSessionListTooltip));
        OnPropertyChanged(nameof(ToggleTasksTooltip));
        OnPropertyChanged(nameof(AttachTooltip));
        OnPropertyChanged(nameof(AttachDialogTitle));
        OnPropertyChanged(nameof(AttachFilterName));
        OnPropertyChanged(nameof(AttachmentHint));

        // The command list carries localized descriptions, so it is rebuilt instead of refreshed.
        RefreshCommandSuggestions();

        // The queue chips carry localized tooltips, so they are rebuilt instead of refreshed.
        RebuildQueue(ActiveSession);
        OnPropertyChanged(nameof(QueueTitle));
        OnPropertyChanged(nameof(QueueHint));

        foreach (var draft in PendingAttachments)
        {
            draft.RefreshLocalizedText();
        }

        foreach (var message in Messages)
        {
            message.RefreshLocalizedText();
        }

        foreach (var item in SessionItems)
        {
            item.RefreshDerivedText();
        }

        RebuildModelOptions();
        RebuildReasoningOptions();
        RebuildToolApprovalOptions();
        RebuildTasks();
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

        // The selection is applied inside the guard above, so the change handler cannot fill the
        // two pickers. Without this refresh they stay empty until the language is switched.
        RebuildReasoningOptions();
        RebuildToolApprovalOptions();
    }

    /// <summary>
    /// Prepares a fresh conversation for the agent the user picked in the tray menu: the agent
    /// becomes the selected one, an empty session takes over and the session list is collapsed so
    /// the compact overlay shows nothing but the conversation.
    /// </summary>
    /// <remarks>
    /// An already empty active conversation is reused instead of adding another one, so repeated
    /// tray clicks do not fill the list with empty sessions.
    /// </remarks>
    /// <param name="agentId">The identifier of the agent to activate.</param>
    /// <returns><see langword="true"/> when the agent exists and is now selected.</returns>
    public bool StartSessionForAgent(string? agentId)
    {
        IsSessionListVisible = false;

        if (!TrySelectAgent(agentId))
        {
            return false;
        }

        if (ActiveSession is null || ActiveSession.Messages.Count > 0)
        {
            NewSession();
        }

        return true;
    }

    /// <summary>
    /// Activates the agent with the given identifier, for callers outside the chat page such as
    /// the tray menu. The agent is looked up in the already loaded list, so the chooser binding
    /// keeps pointing at the same instance.
    /// </summary>
    /// <param name="agentId">The identifier of the agent to activate.</param>
    /// <returns><see langword="true"/> when the agent exists and is now selected.</returns>
    public bool TrySelectAgent(string? agentId)
    {
        if (string.IsNullOrWhiteSpace(agentId))
        {
            return false;
        }

        var match = FindAgent(agentId);

        if (match is null)
        {
            // The store may have gained the agent after the last reload, for example because the
            // agent editor saved it. Reloading once keeps the tray menu in sync with the store.
            ReloadAgents();
            match = FindAgent(agentId);
        }

        if (match is null)
        {
            return false;
        }

        SelectedAgent = match;
        return true;
    }

    private AgentConfig? FindAgent(string agentId) =>
        Agents.FirstOrDefault(agent => string.Equals(agent.Id, agentId, StringComparison.Ordinal));

    partial void OnInputChanged(string value) => RefreshCommandSuggestions();

    /// <summary>Gets the first word of the input, used to name an unknown command in the message.</summary>
    private static string FirstToken(string text)
    {
        var end = text.IndexOfAny([' ', '\t', '\r', '\n']);

        return end < 0 ? text : text[..end];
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

        // The agent default entry shows the agent's model, so the captions follow the switch.
        RebuildModelOptions();
        RebuildReasoningOptions();
    }

    /// <summary>
    /// Loads the persisted conversations and restores the last active one. A missing or unreadable
    /// document simply yields a single empty conversation.
    /// </summary>
    private void ReloadSessions()
    {
        var document = _sessionStore.Load();

        SessionItems.Clear();

        foreach (var session in document.Sessions)
        {
            SessionItems.Add(CreateSessionItem(session));
        }

        var active = SessionItems.FirstOrDefault(item => string.Equals(item.Session.Id, document.ActiveSessionId, StringComparison.Ordinal))
            ?? SessionItems.FirstOrDefault();

        if (active is null)
        {
            var session = ChatSession.CreateEmpty(SelectedAgent?.Id);
            SessionItems.Add(CreateSessionItem(session));
            ActiveSession = session;

            // The document did not exist (first start) or held no session.
            PersistSessions();
            return;
        }

        ActiveSession = active.Session;
    }

    /// <summary>Wraps a conversation for the session list and wires its actions back to this page.</summary>
    private ChatSessionItemViewModel CreateSessionItem(ChatSession session) =>
        new(session, _localization, ActivateSession, DeleteSession, RenameSession);

    /// <summary>
    /// Resolves the images a restored message carries into bubble-ready entries. A file that is gone
    /// (deleted data directory, cleared attachments) is skipped instead of producing a broken image.
    /// </summary>
    /// <param name="message">The stored message.</param>
    /// <returns>The images whose file still exists.</returns>
    private List<ChatMessageImage> ResolveStoredImages(ChatMessageModel message)
    {
        if (_attachments is null || message.Attachments is not { Count: > 0 } attachments)
        {
            return [];
        }

        var images = new List<ChatMessageImage>(attachments.Count);

        foreach (var attachment in attachments)
        {
            if (!_attachments.Exists(attachment))
            {
                continue;
            }

            images.Add(new ChatMessageImage(attachment, _attachments.GetFullPath(attachment)));
        }

        return images;
    }

    /// <summary>Activates the conversation the user picked in the session list.</summary>
    private void ActivateSession(ChatSessionItemViewModel item) => ActiveSession = item.Session;

    /// <summary>
    /// Applies a newly activated conversation: the running stream is aborted, the bubbles are
    /// rebuilt from its messages and the agent it was last used with is selected again.
    /// </summary>
    partial void OnActiveSessionChanged(ChatSession? oldValue, ChatSession? newValue)
    {
        // Stop first, then store what the previous conversation already received.
        _cancellation?.Cancel();

        _ = StopSpeakingAsync();

        if (oldValue is not null && !ReferenceEquals(oldValue, newValue))
        {
            SyncSessionMessages(oldValue);
        }

        Messages.Clear();

        foreach (var message in newValue?.Messages ?? [])
        {
            var restored = TrackSpeech(new ChatMessageItemViewModel(
                _localization,
                _clipboardWriter,
                message.Role,
                message.Content,
                message.Reasoning,
                message.Usage,
                message.EstimatedCost,
                ResolveStoredImages(message),
                message.AttachedText,
                subagentRuns: message.SubagentRuns));

            foreach (var call in message.ToolCalls ?? [])
            {
                restored.RestoreToolCall(call);
            }

            Messages.Add(restored);
        }

        foreach (var item in SessionItems)
        {
            item.IsActive = ReferenceEquals(item.Session, newValue);
        }

        StatusMessage = null;
        RestoreSessionAgent(newValue);

        // The conversation carries its own model choice, so the chooser follows the session.
        SyncModelSelection();
        SyncReasoningSelection();
        SyncToolApprovalSelection();
        AttachTaskList(newValue);
        RebuildQueue(newValue);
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
    private void UpdateAutoTitle(ChatSession session, string text)
    {
        if (session.HasCustomTitle || session.Messages.Count > 0)
        {
            return;
        }

        var collapsed = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        session.Title = collapsed.Length <= AutoTitleLength
            ? collapsed
            : string.Concat(collapsed.AsSpan(0, AutoTitleLength).TrimEnd(), "…");

        SessionItems.FirstOrDefault(item => ReferenceEquals(item.Session, session))?.RefreshDerivedText();
    }

    /// <summary>Writes all conversations and the active one to disk; a failure is reported, not thrown.</summary>
    private void PersistSessions()
    {
        var document = new ChatSessionDocument
        {
            ActiveSessionId = ActiveSession?.Id,
            Sessions = [.. SessionItems.Select(item => item.Session)],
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

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(CanChangeModel));
        OnPropertyChanged(nameof(CanChangeReasoning));
        OnPropertyChanged(nameof(CanChangeToolApproval));
        OnPropertyChanged(nameof(CanAttachFiles));
        AttachFilesCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Stores the picked model with the active conversation. The agent's own model is stored as
    /// "no override", so a later change in the agent editor still reaches this conversation.
    /// </summary>
    partial void OnSelectedModelOptionChanged(ChatModelOption? value)
    {
        if (_isSyncingModelOption || value is null)
        {
            return;
        }

        var session = ActiveSession;

        if (session is null)
        {
            return;
        }

        var modelOverride = string.Equals(value.ModelId, SelectedAgent?.Model, StringComparison.Ordinal)
            ? null
            : value.ModelId;

        if (string.Equals(session.ModelOverride, modelOverride, StringComparison.Ordinal))
        {
            return;
        }

        session.ModelOverride = modelOverride;
        session.Touch();
        PersistSessions();

        // Another model may think - or not - so the reasoning hint follows the choice.
        UpdateReasoningWarning();

        // A model that cannot see pictures must not keep attachments it cannot read.
        OnPropertyChanged(nameof(CanAttachPictures));
        OnPropertyChanged(nameof(CanAttachFiles));
        AttachFilesCommand.NotifyCanExecuteChanged();

        if (!value.SupportsVision)
        {
            var pictures = PendingAttachments.Where(draft => draft.IsImage).ToList();

            if (pictures.Count > 0)
            {
                foreach (var picture in pictures)
                {
                    PendingAttachments.Remove(picture);
                }

                StatusMessage = _localization["Chat.Attachment.ModelNoVision"];
            }
        }
    }

    /// <summary>
    /// Stores the picked reasoning level with the active conversation. The level the agent already
    /// uses is stored as "no override", so a later change in the agent editor still reaches this
    /// conversation - the same rule the model chooser follows.
    /// </summary>
    /// <param name="value">Index of the selected entry, 0 for "the agent decides".</param>
    partial void OnSelectedReasoningIndexChanged(int value)
    {
        if (_isSyncingReasoningIndex)
        {
            return;
        }

        var session = ActiveSession;

        if (session is null)
        {
            return;
        }

        var level = ReasoningEffortOptions.SessionLevelAt(value);
        var overrideLevel = level == SelectedAgent?.ReasoningEffort ? null : level;

        if (session.ReasoningEffortOverride != overrideLevel)
        {
            session.ReasoningEffortOverride = overrideLevel;
            session.Touch();
            PersistSessions();
        }

        UpdateReasoningWarning();
    }

    /// <summary>
    /// Stores the picked approval level with the active conversation, so the next message of this
    /// conversation runs with it even after a restart.
    /// </summary>
    partial void OnSelectedToolApprovalIndexChanged(int value)
    {
        if (_isSyncingToolApprovalIndex)
        {
            return;
        }

        var session = ActiveSession;

        if (session is null)
        {
            return;
        }

        var mode = ToolApprovalOptions.ModeAt(value);

        if (session.ToolApprovalMode != mode)
        {
            session.ToolApprovalMode = mode;
            session.Touch();
            PersistSessions();
        }
    }

    /// <summary>Rebuilds the captions of the approval selector and re-points it at the conversation.</summary>
    private void RebuildToolApprovalOptions()
    {
        _isSyncingToolApprovalIndex = true;

        try
        {
            ToolApprovalLevels.Clear();

            foreach (var mode in ToolApprovalOptions.All)
            {
                ToolApprovalLevels.Add(_localization[ToolApprovalOptions.CaptionKey(mode)]);
            }
        }
        finally
        {
            _isSyncingToolApprovalIndex = false;
        }

        SyncToolApprovalSelection();
    }

    /// <summary>Points the approval selector at the level of the active conversation.</summary>
    private void SyncToolApprovalSelection()
    {
        _isSyncingToolApprovalIndex = true;

        try
        {
            SelectedToolApprovalIndex = ToolApprovalOptions.IndexOf(
                ActiveSession?.ToolApprovalMode ?? ToolApprovalMode.Autopilot);
        }
        finally
        {
            _isSyncingToolApprovalIndex = false;
        }
    }

    /// <summary>
    /// Builds the context that tells the kernel which session and level the next call runs with.
    /// Returns <see langword="null"/> without a session, which lets every tool call through.
    /// </summary>
    /// <returns>The context of the running request, or <see langword="null"/>.</returns>
    private ToolApprovalContext? CreateToolApprovalContext()
    {
        var session = ActiveSession;

        return session is null ? null : new ToolApprovalContext(session.Id, session.ToolApprovalMode);
    }

    /// <summary>Rebuilds the captions of the reasoning selector and re-points it at the conversation.</summary>
    private void RebuildReasoningOptions()
    {
        _isSyncingReasoningIndex = true;

        try
        {
            ReasoningOptions.Clear();

            foreach (var level in ReasoningEffortOptions.ForSession)
            {
                ReasoningOptions.Add(_localization[ReasoningEffortOptions.CaptionKey(level)]);
            }
        }
        finally
        {
            _isSyncingReasoningIndex = false;
        }

        SyncReasoningSelection();
    }

    /// <summary>Points the reasoning selector at the override of the active conversation.</summary>
    private void SyncReasoningSelection()
    {
        _isSyncingReasoningIndex = true;

        try
        {
            SelectedReasoningIndex = ReasoningEffortOptions.SessionIndexOf(ActiveSession?.ReasoningEffortOverride);
        }
        finally
        {
            _isSyncingReasoningIndex = false;
        }

        UpdateReasoningWarning();
    }

    /// <summary>Gets the level the next request uses: the session override, else the agent's choice.</summary>
    private ReasoningEffortLevel CurrentReasoningLevel
        => ActiveSession?.ReasoningEffortOverride ?? SelectedAgent?.ReasoningEffort ?? ReasoningEffortLevel.Default;

    /// <summary>
    /// Recomputes the warning line. The value only reaches a provider that forwards
    /// <c>reasoning_effort</c>; LM Studio and Ollama control thinking in their own model settings.
    /// The stored level is never rewritten - it becomes effective again with another provider.
    /// </summary>
    private void UpdateReasoningWarning()
    {
        // The catalog knows the model and says it does not think at all - then no level helps.
        if (!AcceptsReasoningOutput())
        {
            ReasoningWarning = _localization["Reasoning.ModelUnsupported"];
            return;
        }

        var level = CurrentReasoningLevel;
        var profile = _providers.ActiveProfile;
        var providerName = string.IsNullOrWhiteSpace(profile.DisplayName)
            ? profile.Kind.ToString()
            : profile.DisplayName;

        ReasoningWarning = ReasoningEffortPolicy.IsUnsupported(level, profile.Kind)
            ? _localization.Get(
                "Reasoning.Unsupported",
                _localization[ReasoningEffortOptions.CaptionKey(level)],
                providerName)
            : null;
    }

    /// <summary>Re-evaluates the warning line after the active provider changed.</summary>
    private void OnProviderChanged(object? sender, ModelProviderChangedEventArgs args) => UpdateReasoningWarning();

    /// <summary>Reloads the selectable models from the configured provider.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand]
    private async Task LoadModelsAsync()
    {
        if (IsLoadingModels)
        {
            return;
        }

        IsLoadingModels = true;

        try
        {
            // Makes sure the chooser shows the capabilities of the current snapshot. The call is
            // free as soon as the daily copy is loaded; a failed download keeps the old list.
            await _metadata.RefreshAsync().ConfigureAwait(true);

            var result = await _catalog.GetModelsAsync().ConfigureAwait(true);

            _availableModels = result.IsSuccess ? result.Models : [];

            if (!result.IsSuccess)
            {
                StatusMessage = _localization.Get("Chat.Model.LoadFailed", _localization[FailureReasonKey]);
            }

            RebuildModelOptions();
        }
        catch (Exception exception)
        {
            _availableModels = [];
            RebuildModelOptions();
            StatusMessage = _localization.Get("Chat.Model.LoadFailed", exception.Message);
        }
        finally
        {
            IsLoadingModels = false;
        }
    }

    /// <summary>
    /// Rebuilds the chooser from the agent default, the models the provider currently lists and, if
    /// nothing else matches, the model the conversation still remembers.
    /// </summary>
    private void RebuildModelOptions()
    {
        var agentModel = SelectedAgent?.Model;
        var sessionOverride = ActiveSession?.ModelOverride;

        _isSyncingModelOption = true;

        try
        {
            ModelOptions.Clear();
            ModelOptions.Add(new ChatModelOption(
                null,
                _localization["Chat.Model.AgentDefault"],
                string.IsNullOrWhiteSpace(agentModel) ? null : agentModel));

            foreach (var entry in _availableModels)
            {
                ModelOptions.Add(new ChatModelOption(
                    entry.Id,
                    entry.Caption,
                    capabilities: entry.Capabilities,
                    contextLabel: entry.ContextLabel,
                    priceLabel: ResolvePriceLabel(entry)));
            }

            // A model stored with the conversation stays listed even when the provider no longer
            // offers it; it is marked instead of silently disappearing.
            if (!string.IsNullOrEmpty(sessionOverride)
                && !ModelOptions.Any(option => string.Equals(option.ModelId, sessionOverride, StringComparison.Ordinal)))
            {
                ModelOptions.Add(new ChatModelOption(
                    sessionOverride,
                    sessionOverride,
                    _localization["Chat.Model.Unavailable"],
                    isUnavailable: true));
            }
        }
        finally
        {
            _isSyncingModelOption = false;
        }

        SyncModelSelection();
    }

    /// <summary>
    /// Returns the price line of a model. Local providers bill nothing and publish no prices, so
    /// their models say so explicitly instead of leaving the field empty — an empty line would
    /// read like "unknown" rather than "runs on your own machine".
    /// </summary>
    /// <param name="entry">The catalog entry to describe.</param>
    /// <returns>The localized price line, or <see langword="null"/> when there is nothing to say.</returns>
    private string? ResolvePriceLabel(ModelCatalogEntry entry)
    {
        if (entry.HasPriceLabel)
        {
            return entry.PriceLabel;
        }

        return _providers.ActiveProfile.Kind is ModelProviderKind.LmStudio or ModelProviderKind.Ollama
            ? _localization["Model.Price.Local"]
            : null;
    }

    /// <summary>Points the chooser at the override of the active conversation, else at the agent model.</summary>
    private void SyncModelSelection()
    {
        _isSyncingModelOption = true;

        try
        {
            var sessionOverride = ActiveSession?.ModelOverride;

            SelectedModelOption = ModelOptions.FirstOrDefault(option => string.Equals(option.ModelId, sessionOverride, StringComparison.Ordinal))
                ?? ModelOptions.FirstOrDefault(option => option.ModelId is null)
                ?? ModelOptions.FirstOrDefault();
        }
        finally
        {
            _isSyncingModelOption = false;
        }
    }

    /// <summary>
    /// Tells whether the model of the next request may show a reasoning trace. When the catalog
    /// knows the model and the provider said it cannot think, reasoning fragments are dropped;
    /// an unknown or unavailable model keeps whatever the provider streams.
    /// </summary>
    /// <returns><see langword="true"/> when reasoning output should be displayed.</returns>
    private bool AcceptsReasoningOutput()
    {
        var modelId = ResolveRequestAgent()?.Model;

        if (string.IsNullOrWhiteSpace(modelId))
        {
            return true;
        }

        var entry = _availableModels.FirstOrDefault(
            candidate => string.Equals(candidate.Id, modelId, StringComparison.OrdinalIgnoreCase));

        return entry?.SupportsReasoning ?? true;
    }

    /// <summary>
    /// Returns the agent used for the next request: the selected agent, with its model and its
    /// reasoning level replaced when the conversation overrides them.
    /// <see cref="AgentConfig.Model"/> and <see cref="AgentConfig.ReasoningEffort"/> themselves are
    /// never changed.
    /// </summary>
    private AgentConfig? ResolveRequestAgent()
    {
        var agent = SelectedAgent;

        if (agent is null)
        {
            return null;
        }

        var modelOverride = ActiveSession?.ModelOverride;
        var reasoningOverride = ActiveSession?.ReasoningEffortOverride;

        var hasModelOverride = !string.IsNullOrEmpty(modelOverride)
            && !string.Equals(agent.Model, modelOverride, StringComparison.Ordinal);

        var hasReasoningOverride = reasoningOverride is not null
            && reasoningOverride != agent.ReasoningEffort;

        if (!hasModelOverride && !hasReasoningOverride)
        {
            return agent;
        }

        return new AgentConfig
        {
            Id = agent.Id,
            Name = agent.Name,
            Description = agent.Description,
            SystemPrompt = agent.SystemPrompt,
            Model = hasModelOverride ? modelOverride! : agent.Model,
            Temperature = agent.Temperature,
            MaxTokens = agent.MaxTokens,
            ReasoningEffort = reasoningOverride ?? agent.ReasoningEffort,
            EnabledPlugins = [.. agent.EnabledPlugins],
            CreatedAt = agent.CreatedAt,
            UpdatedAt = agent.UpdatedAt,
        };
    }
}
