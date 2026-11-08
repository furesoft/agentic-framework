using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Runs the Telegram channel: polls updates, binds chats to sessions and forwards messages to an agent.
/// </summary>
/// <remarks>
/// <para>
/// The channel is a transport. It owns no conversation of its own: a chat is mapped to a
/// <see cref="ChatSession"/> through <see cref="ChatSession.TelegramChatId"/>, and answers are written
/// into that session, so a conversation can be continued on the desktop after it started on a phone.
/// </para>
/// <para>
/// Updates are handled one message at a time per chat but in parallel across chats, because a long
/// answer in one chat must not block another one. A single <c>getUpdates</c> consumer is required by
/// the Bot API; a second instance of the application therefore reports
/// <see cref="TelegramBridgeState.Conflict"/> instead of stealing updates.
/// </para>
/// </remarks>
public sealed class TelegramBridge : ITelegramBridge
{
    /// <summary>Largest photo the channel downloads; the Bot API rejects larger direct downloads.</summary>
    private const long MaxPhotoBytes = 10L * 1024 * 1024;

    /// <summary>Largest voice or audio file the channel downloads.</summary>
    private const long MaxAudioBytes = 20L * 1024 * 1024;

    /// <summary>Interval between two edits of the same message, to stay below Telegram's flood limit.</summary>
    private static readonly TimeSpan EditInterval = TimeSpan.FromSeconds(1);

    /// <summary>Interval between two "typing …" indicators; the indicator itself expires after five seconds.</summary>
    private static readonly TimeSpan TypingInterval = TimeSpan.FromSeconds(4);

    /// <summary>How long an approval question waits for an answer before the call is denied.</summary>
    private static readonly TimeSpan ApprovalTimeout = TimeSpan.FromMinutes(2);

    /// <summary>How long the host may think about an unknown chat before it counts as denied.</summary>
    private static readonly TimeSpan ChatApprovalTimeout = TimeSpan.FromMinutes(2);

    private readonly IAppSettingsService _settingsService;
    private readonly ITelegramBotApiFactory _apiFactory;
    private readonly ITelegramOffsetStore _offsets;
    private readonly ISecretProtector _protector;
    private readonly ISemanticKernelService _kernel;
    private readonly IChatSessionStore _sessions;
    private readonly IAgentConfigStore _agents;
    private readonly IChatAttachmentStore _attachments;
    private readonly ISpeechRecognitionService _speechRecognition;
    private readonly ISpeechAudioFileService _speechAudio;
    private readonly ILocalizationService _localization;
    private readonly IModelCatalogService? _models;
    private readonly ITelegramChatApprovalPrompt? _approvalPrompt;
    private readonly ILogger<TelegramBridge> _logger;

    private readonly object _stateLock = new();
    private readonly object _sessionLock = new();
    private readonly ConcurrentDictionary<long, SemaphoreSlim> _chatGates = new();
    private readonly ConcurrentDictionary<long, CancellationTokenSource> _runningChats = new();
    private readonly ConcurrentDictionary<string, TaskCompletionSource<ToolApprovalChoice?>> _pendingApprovals = new();
    private readonly ConcurrentDictionary<long, byte> _rejectedChats = new();
    private readonly ConcurrentDictionary<long, byte> _pendingChatApprovals = new();

    /// <summary>
    /// Model ids behind the short callback data of the last <c>/model</c> list per chat. The Bot API
    /// caps callback data at 64 bytes, and a model id can be longer than that, so the buttons only
    /// carry an index into this list.
    /// </summary>
    private readonly ConcurrentDictionary<long, IReadOnlyList<string>> _modelChoices = new();

    /// <summary>
    /// Message id of the last <c>/model</c> list per chat. A press on one of its buttons replaces the
    /// list with its result, so the chat shows the outcome right where the choice was made and the
    /// buttons disappear.
    /// </summary>
    private readonly ConcurrentDictionary<long, long> _modelListMessages = new();

    private readonly List<Task> _inFlight = [];

    private CancellationTokenSource? _loopCts;
    private Task? _loopTask;
    private TelegramBridgeState _state = TelegramBridgeState.Stopped;
    private TelegramBotIdentity? _identity;
    private string? _lastError;
    private long _handledMessages;

    /// <summary>Initializes a new instance of the <see cref="TelegramBridge"/> class.</summary>
    /// <param name="settingsService">Application settings.</param>
    /// <param name="apiFactory">Creates the Bot API client for the configured token.</param>
    /// <param name="offsets">Persists the polling position.</param>
    /// <param name="protector">Decrypts the stored token.</param>
    /// <param name="kernel">Kernel that answers a message.</param>
    /// <param name="sessions">Session store the chat is bound to.</param>
    /// <param name="agents">Agent catalog.</param>
    /// <param name="attachments">Store for incoming files.</param>
    /// <param name="speechRecognition">Transcribes voice messages.</param>
    /// <param name="speechAudio">Renders answers as a voice note.</param>
    /// <param name="localization">Localized texts.</param>
    /// <param name="logger">Logger.</param>
    /// <param name="approvalPrompt">
    /// Asks the host whether an unknown chat may talk to the bot. Without a prompt the chat is told
    /// its own identifier instead.
    /// </param>
    /// <param name="modelCatalog">
    /// Lists the models of the active provider for <c>/model</c>. Without a catalog the command
    /// reports that the list is unavailable.
    /// </param>
    public TelegramBridge(
        IAppSettingsService settingsService,
        ITelegramBotApiFactory apiFactory,
        ITelegramOffsetStore offsets,
        ISecretProtector protector,
        ISemanticKernelService kernel,
        IChatSessionStore sessions,
        IAgentConfigStore agents,
        IChatAttachmentStore attachments,
        ISpeechRecognitionService speechRecognition,
        ISpeechAudioFileService speechAudio,
        ILocalizationService localization,
        ILogger<TelegramBridge> logger,
        ITelegramChatApprovalPrompt? approvalPrompt = null,
        IModelCatalogService? modelCatalog = null)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _apiFactory = apiFactory ?? throw new ArgumentNullException(nameof(apiFactory));
        _offsets = offsets ?? throw new ArgumentNullException(nameof(offsets));
        _protector = protector ?? throw new ArgumentNullException(nameof(protector));
        _kernel = kernel ?? throw new ArgumentNullException(nameof(kernel));
        _sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        _agents = agents ?? throw new ArgumentNullException(nameof(agents));
        _attachments = attachments ?? throw new ArgumentNullException(nameof(attachments));
        _speechRecognition = speechRecognition ?? throw new ArgumentNullException(nameof(speechRecognition));
        _speechAudio = speechAudio ?? throw new ArgumentNullException(nameof(speechAudio));
        _localization = localization ?? throw new ArgumentNullException(nameof(localization));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _approvalPrompt = approvalPrompt;
        _models = modelCatalog;
    }

    /// <inheritdoc />
    public event EventHandler<TelegramBridgeState>? StateChanged;

    /// <inheritdoc />
    public event EventHandler? ActivityChanged;

    /// <inheritdoc />
    public event EventHandler? AllowedChatsChanged;

    /// <inheritdoc />
    public TelegramBridgeState State
    {
        get
        {
            lock (_stateLock)
            {
                return _state;
            }
        }
    }

    /// <inheritdoc />
    public TelegramBotIdentity? Identity
    {
        get
        {
            lock (_stateLock)
            {
                return _identity;
            }
        }
    }

    /// <inheritdoc />
    public string? LastError
    {
        get
        {
            lock (_stateLock)
            {
                return _lastError;
            }
        }
    }

    /// <inheritdoc />
    public long HandledMessages => Interlocked.Read(ref _handledMessages);

    private TelegramChannelSettings Channel => _settingsService.Current.Telegram;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        TelegramChannelSettings channel;
        string? token;

        lock (_stateLock)
        {
            if (_loopTask is not null)
            {
                return Task.CompletedTask;
            }

            channel = Channel;
            token = channel.ResolveBotToken(_protector);

            if (!channel.Enabled)
            {
                SetStateLocked(TelegramBridgeState.Stopped, null);
                return Task.CompletedTask;
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                SetStateLocked(TelegramBridgeState.Stopped, _localization.Get("Telegram.Error.NoToken"));
                return Task.CompletedTask;
            }

            channel.NormalizeAllowedChatIds();

            if (channel.AllowedChatIds.Count == 0)
            {
                // Discovery mode: nobody is allowed, but every chat learns its own id from the
                // refusal, so the allow-list can be filled without a second tool.
                _logger.LogInformation(
                    "Der Telegram-Kanal startet ohne Allow-List. Eingehende Chats erhalten nur ihre Chat-Id.");
            }

            _identity = null;
            SetStateLocked(TelegramBridgeState.Starting, null);

            _loopCts = new CancellationTokenSource();
            var loopToken = _loopCts.Token;
            var capturedToken = token;

            _loopTask = Task.Run(() => RunAsync(capturedToken, loopToken), CancellationToken.None);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        CancellationTokenSource? cts;
        Task? loop;

        lock (_stateLock)
        {
            cts = _loopCts;
            loop = _loopTask;
            _loopCts = null;
            _loopTask = null;
        }

        foreach (var running in _runningChats.Values)
        {
            TryCancel(running);
        }

        if (cts is null)
        {
            SetState(TelegramBridgeState.Stopped, null);
            return;
        }

        TryCancel(cts);

        if (loop is not null)
        {
            try
            {
                await loop.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
            {
                _logger.LogDebug(ex, "Der Telegram-Poller wurde beim Beenden nicht rechtzeitig fertig.");
            }
        }

        cts.Dispose();
        SetState(TelegramBridgeState.Stopped, null);
    }

    /// <inheritdoc />
    public async Task ApplySettingsAsync(CancellationToken cancellationToken = default)
    {
        var wasEnabled = State != TelegramBridgeState.Stopped || _loopTask is not null;

        Channel.NormalizeAllowedChatIds();

        if (!Channel.Enabled)
        {
            await StopAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        if (wasEnabled)
        {
            await StopAsync(cancellationToken).ConfigureAwait(false);
        }

        await StartAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<TelegramBotIdentity?> TestConnectionAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        try
        {
            using var api = _apiFactory.Create(token.Trim());
            return await api.GetMeAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Der Telegram-Token konnte nicht geprüft werden.");
            return null;
        }
    }

    private async Task RunAsync(string token, CancellationToken cancellationToken)
    {
        ITelegramBotApi? api = null;

        try
        {
            api = _apiFactory.Create(token);

            await api.DeleteWebhookAsync(cancellationToken).ConfigureAwait(false);

            var identity = await api.GetMeAsync(cancellationToken).ConfigureAwait(false);

            if (identity is null)
            {
                SetState(TelegramBridgeState.Failed, _localization.Get("Telegram.Error.NoIdentity"));
                return;
            }

            lock (_stateLock)
            {
                _identity = identity;
            }

            var fingerprint = api.TokenFingerprint;
            var offset = _offsets.Read(fingerprint);

            SetState(TelegramBridgeState.Running, null);
            _logger.LogInformation(
                "Der Telegram-Kanal läuft als {Handle} und verarbeitet ab Update {Offset}.",
                identity.Handle,
                offset);

            while (!cancellationToken.IsCancellationRequested)
            {
                TelegramPollResult poll;

                try
                {
                    poll = await api.GetUpdatesAsync(offset, 25, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Der Telegram-Abruf ist fehlgeschlagen.");
                    SetError(_localization.Get("Telegram.Error.Poll", ex.Message));

                    if (!await DelayAsync(TimeSpan.FromSeconds(5), cancellationToken).ConfigureAwait(false))
                    {
                        break;
                    }

                    continue;
                }

                if (!poll.Result.Ok)
                {
                    if (!await HandlePollFailureAsync(poll.Result, cancellationToken).ConfigureAwait(false))
                    {
                        break;
                    }

                    continue;
                }

                foreach (var message in poll.Messages)
                {
                    offset = message.UpdateId + 1;
                    _offsets.Write(fingerprint, offset);

                    var capturedApi = api;
                    var capturedMessage = message;
                    _inFlight.Add(Task.Run(
                        () => DispatchAsync(capturedApi, capturedMessage, cancellationToken),
                        CancellationToken.None));
                }

                _inFlight.RemoveAll(static task => task.IsCompleted);
            }
        }
        catch (OperationCanceledException)
        {
            // Shutdown.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Der Telegram-Kanal wurde unerwartet beendet.");
            SetState(TelegramBridgeState.Failed, _localization.Get("Telegram.Error.Generic", ex.Message));
        }
        finally
        {
            api?.Dispose();

            lock (_stateLock)
            {
                _loopTask = null;
                _loopCts?.Dispose();
                _loopCts = null;

                if (_state is not (TelegramBridgeState.Failed or TelegramBridgeState.Conflict))
                {
                    _state = TelegramBridgeState.Stopped;
                }
            }

            StateChanged?.Invoke(this, State);
        }
    }

    /// <summary>Reacts to a failed poll; returns <see langword="false"/> when the loop must end.</summary>
    /// <param name="result">Failed result.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see langword="true"/> to continue polling.</returns>
    private async Task<bool> HandlePollFailureAsync(TelegramBotResult result, CancellationToken cancellationToken)
    {
        if (result.IsConflict)
        {
            SetState(TelegramBridgeState.Conflict, _localization.Get("Telegram.Error.Conflict"));
            _logger.LogWarning("Ein weiterer Prozess liest bereits die Telegram-Updates dieses Bots.");
            return false;
        }

        if (result.ErrorCode is 401 or 404)
        {
            SetState(TelegramBridgeState.Failed, _localization.Get("Telegram.Error.Unauthorized"));
            _logger.LogWarning("Der Telegram-Token wurde abgelehnt: {Description}", result.Description);
            return false;
        }

        SetError(_localization.Get("Telegram.Error.Poll", result.Description ?? string.Empty));

        var wait = result.RetryAfter is > 0
            ? TimeSpan.FromSeconds(Math.Min(result.RetryAfter.Value, 60))
            : TimeSpan.FromSeconds(3);

        return await DelayAsync(wait, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<bool> DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    /// <summary>Serializes the handling of one chat and ignores further messages while it runs.</summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="message">Incoming update.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task DispatchAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        CancellationToken cancellationToken)
    {
        if (message.IsCallbackQuery)
        {
            await HandleCallbackAsync(api, message, cancellationToken).ConfigureAwait(false);
            return;
        }

        var gate = _chatGates.GetOrAdd(message.ChatId, static _ => new SemaphoreSlim(1, 1));

        try
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        using var chatCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _runningChats[message.ChatId] = chatCts;

        try
        {
            await HandleMessageAsync(api, message, chatCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Stopped or cancelled by /stop.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Eine Telegram-Nachricht konnte nicht verarbeitet werden.");
            await TrySendAsync(api, message.ChatId, _localization.Get("Telegram.Error.Generic", ex.Message), cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _runningChats.TryRemove(message.ChatId, out _);
            gate.Release();
        }
    }

    /// <summary>
    /// Asks the host whether a chat that is not on the allow-list may talk to the bot.
    /// </summary>
    /// <param name="api">Client the answer is sent with.</param>
    /// <param name="message">The message that came from an unknown chat.</param>
    /// <param name="cancellationToken">Token of the run.</param>
    /// <returns><see langword="true"/> when the chat was approved and may be handled now.</returns>
    /// <remarks>
    /// Asking in the desktop is the primary path. When no dialog can be shown, the chat is told its
    /// own identifier instead, so the id can still be put on the list by hand. The question is asked
    /// once per chat at a time: a chat that keeps writing does not stack dialogs.
    /// After a successful approval the triggering message is not answered by the model – it is only
    /// the handshake that opened the dialog.
    /// </remarks>
    private async Task<bool> TryApproveUnknownChatAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        CancellationToken cancellationToken)
    {
        var prompt = _approvalPrompt;
        var chatIdText = message.ChatId.ToString(CultureInfo.InvariantCulture);

        if (prompt is null || !IsPromptAvailable(prompt))
        {
            if (_rejectedChats.TryAdd(message.ChatId, 0))
            {
                await TrySendAsync(
                    api,
                    message.ChatId,
                    _localization.Get("Telegram.Text.NotAllowed", chatIdText),
                    cancellationToken).ConfigureAwait(false);
            }

            _logger.LogInformation(
                "Ein Telegram-Chat ({ChatId}) steht nicht auf der Allow-List; es kann kein Dialog angezeigt werden.",
                message.ChatId);

            return false;
        }

        if (!_pendingChatApprovals.TryAdd(message.ChatId, 0))
        {
            _logger.LogInformation(
                "Für den Telegram-Chat ({ChatId}) läuft bereits eine Freigabeanfrage.",
                message.ChatId);

            return false;
        }

        try
        {
            var request = new TelegramChatApprovalRequest(
                message.ChatId,
                message.UserName,
                message.ChatTitle);

            var approved = false;

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(ChatApprovalTimeout);

            try
            {
                approved = await prompt.AskAsync(request, timeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation(
                    "Die Freigabeanfrage für den Telegram-Chat ({ChatId}) wurde nicht beantwortet.",
                    message.ChatId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Die Freigabeanfrage für einen Telegram-Chat ist fehlgeschlagen.");
            }

            if (!approved)
            {
                await TrySendAsync(
                    api,
                    message.ChatId,
                    _localization.Get("Telegram.Text.ApprovalDenied", chatIdText),
                    cancellationToken).ConfigureAwait(false);

                _rejectedChats.TryAdd(message.ChatId, 0);
                _logger.LogInformation("Die Freigabe für den Telegram-Chat ({ChatId}) wurde abgelehnt.", message.ChatId);

                return false;
            }

            Channel.Approve(message.ChatId, message.UserName ?? message.ChatTitle);
            Channel.NormalizeAllowedChatIds();
            _settingsService.Save();
            _rejectedChats.TryRemove(message.ChatId, out _);
            RaiseAllowedChatsChanged();

            await TrySendAsync(
                api,
                message.ChatId,
                _localization.Get("Telegram.Text.Approved"),
                cancellationToken).ConfigureAwait(false);

            _logger.LogInformation("Der Telegram-Chat ({ChatId}) wurde freigegeben.", message.ChatId);

            return true;
        }
        finally
        {
            _pendingChatApprovals.TryRemove(message.ChatId, out _);
        }
    }

    /// <summary>
    /// Reads <see cref="ITelegramChatApprovalPrompt.IsAvailable"/> without letting a host-side
    /// exception escape into the polling loop.
    /// </summary>
    private bool IsPromptAvailable(ITelegramChatApprovalPrompt prompt)
    {
        try
        {
            return prompt.IsAvailable;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Die Verfügbarkeit des Freigabedialogs konnte nicht ermittelt werden.");
            return false;
        }
    }

    /// <summary>
    /// Raises <see cref="AllowedChatsChanged"/>; a broken subscriber must not tear down the polling loop.
    /// </summary>
    private void RaiseAllowedChatsChanged()
    {
        try
        {
            AllowedChatsChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ein Abonnent der Allow-List-Änderung ist fehlgeschlagen.");
        }
    }

    private async Task HandleMessageAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        CancellationToken cancellationToken)
    {
        var channel = Channel;
        var approvedNow = false;

        if (!channel.IsAllowed(message.ChatId))
        {
            if (!await TryApproveUnknownChatAsync(api, message, cancellationToken).ConfigureAwait(false))
            {
                return;
            }

            channel = Channel;
            approvedNow = true;
        }

        switch (TelegramCommandParser.Parse(message))
        {
            case TelegramCommand.Start:
                await ReplyAsync(api, message.ChatId, BuildWelcomeText(), cancellationToken).ConfigureAwait(false);
                return;

            case TelegramCommand.Help:
                await ReplyAsync(api, message.ChatId, BuildHelpText(), cancellationToken).ConfigureAwait(false);
                return;

            case TelegramCommand.WhoAmI:
                await ReplyAsync(api, message.ChatId, BuildWhoAmIText(message), cancellationToken).ConfigureAwait(false);
                return;

            case TelegramCommand.Status:
                await ReplyAsync(api, message.ChatId, BuildStatusText(message.ChatId), cancellationToken).ConfigureAwait(false);
                return;

            case TelegramCommand.New:
                var created = ResetSession(message.ChatId, message.UserName);
                await ReplyAsync(
                    api,
                    message.ChatId,
                    _localization.Get("Telegram.Text.NewSession", DescribeAgent(created.AgentId)),
                    cancellationToken).ConfigureAwait(false);
                return;

            case TelegramCommand.Agent:
                await HandleAgentCommandAsync(api, message, cancellationToken).ConfigureAwait(false);
                return;

            case TelegramCommand.Model:
                await HandleModelCommandAsync(api, message, cancellationToken).ConfigureAwait(false);
                return;

            case TelegramCommand.Stop:
                if (_runningChats.TryGetValue(message.ChatId, out var running))
                {
                    TryCancel(running);
                    await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.Stopped"), cancellationToken)
                        .ConfigureAwait(false);
                }
                else
                {
                    await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.NothingToStop"), cancellationToken)
                        .ConfigureAwait(false);
                }

                return;
        }

        if (approvedNow)
        {
            // Die Nachricht, die die Freigabe ausgelöst hat, ist nur ein Handshake und
            // geht nicht an das Modell – der Chat schreibt anschließend seine echte Frage.
            _logger.LogInformation(
                "Die Freigabenachricht des Telegram-Chats ({ChatId}) wird nicht an das Modell weitergeleitet.",
                message.ChatId);

            return;
        }

        await AnswerAsync(api, message, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleAgentCommandAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        CancellationToken cancellationToken)
    {
        var argument = message.CommandArguments;
        var agents = _agents.Load();

        if (string.IsNullOrWhiteSpace(argument))
        {
            if (agents.Count == 0)
            {
                await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.NoAgents"), cancellationToken)
                    .ConfigureAwait(false);
                return;
            }

            var list = string.Join(
                "\n",
                agents.Select(agent => $"• <code>{TelegramMarkupConverter.Escape(agent.Id)}</code> — {TelegramMarkupConverter.Escape(agent.Name)}"));

            await ReplyAsync(
                api,
                message.ChatId,
                _localization.Get("Telegram.Text.AgentList", list),
                cancellationToken).ConfigureAwait(false);
            return;
        }

        var match = agents.FirstOrDefault(agent =>
            string.Equals(agent.Id, argument, StringComparison.OrdinalIgnoreCase)
            || string.Equals(agent.Name, argument, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            await ReplyAsync(
                api,
                message.ChatId,
                _localization.Get("Telegram.Text.AgentUnknown", TelegramMarkupConverter.Escape(argument)),
                cancellationToken).ConfigureAwait(false);
            return;
        }

        var session = MutateSession(message.ChatId, message.UserName, current => current.AgentId = match.Id);

        await ReplyAsync(
            api,
            message.ChatId,
            _localization.Get("Telegram.Text.AgentSelected", TelegramMarkupConverter.Escape(match.Name)),
            cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Der Telegram-Chat {ChatId} nutzt jetzt den Agenten {Agent} in Sitzung {Session}.",
            message.ChatId,
            match.Name,
            session.Id);
    }

    /// <summary>Caps how many models the list prints, so the message stays under the Bot API limit.</summary>
    private const int MaxListedModels = 30;

    /// <summary>Longest label a model button carries before it is shortened with an ellipsis.</summary>
    private const int MaxButtonLabel = 48;

    /// <summary>Lists the models the provider offers, or switches the chat to one.</summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="message">Incoming message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task HandleModelCommandAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        CancellationToken cancellationToken)
    {
        var argument = message.CommandArguments?.Trim();
        var session = FindSession(message.ChatId);

        if (string.Equals(argument, "reset", StringComparison.OrdinalIgnoreCase)
            || string.Equals(argument, "default", StringComparison.OrdinalIgnoreCase))
        {
            var reset = MutateSession(message.ChatId, message.UserName, current => current.ModelOverride = null);
            var defaultModel = DescribeDefaultModel(reset.AgentId);

            await ReplyAsync(
                api,
                message.ChatId,
                _localization.Get("Telegram.Text.ModelReset", TelegramMarkupConverter.Escape(defaultModel)),
                cancellationToken).ConfigureAwait(false);
            return;
        }

        if (string.IsNullOrWhiteSpace(argument))
        {
            await ShowModelListAsync(api, message, session, cancellationToken).ConfigureAwait(false);
            return;
        }

        var models = await LoadModelsAsync(cancellationToken).ConfigureAwait(false);

        if (models is null)
        {
            await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.ModelFailed"), cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        if (models.Count == 0)
        {
            await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.ModelNone"), cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        // Accepts a number from the printed list as well as the id or the display name, because the
        // chat shows both and a phone keyboard makes long ids painful to type.
        var match = MatchModel(models, argument);

        if (match is null)
        {
            await ReplyAsync(
                api,
                message.ChatId,
                _localization.Get("Telegram.Text.ModelUnknown", TelegramMarkupConverter.Escape(argument)),
                cancellationToken).ConfigureAwait(false);
            return;
        }

        await SelectModelAsync(api, message.ChatId, message.UserName, match, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Sends the current model plus one button per selectable model.</summary>
    private async Task ShowModelListAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        ChatSession? session,
        CancellationToken cancellationToken)
    {
        var models = await LoadModelsAsync(cancellationToken).ConfigureAwait(false);

        if (models is null)
        {
            await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.ModelFailed"), cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        if (models.Count == 0)
        {
            await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.ModelNone"), cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        var overrideModel = session?.ModelOverride;
        var active = string.IsNullOrWhiteSpace(overrideModel)
            ? DescribeDefaultModel(session?.AgentId)
            : overrideModel!;

        // The index is what a button sends back: ids easily exceed the 64-byte callback limit.
        _modelChoices[message.ChatId] = [.. models.Select(static model => model.Id)];

        var listed = models.Count > MaxListedModels ? models.Take(MaxListedModels).ToList() : models;

        var lines = listed.Select((model, index) =>
        {
            var selected = string.Equals(model.Id, overrideModel, StringComparison.OrdinalIgnoreCase);
            var marker = selected ? "▸ " : string.Empty;

            return $"{marker}{index + 1}. <code>{TelegramMarkupConverter.Escape(model.Id)}</code>";
        });

        var html = _localization.Get(
            "Telegram.Text.ModelList",
            TelegramMarkupConverter.Escape(active),
            string.Join("\n", lines));

        var buttons = listed
            .Select((model, index) => new TelegramInlineButton(
                ShortenLabel($"{index + 1}. {model.Caption}"),
                $"mdl:{index}"))
            .ToList();

        if (string.IsNullOrWhiteSpace(overrideModel) is false)
        {
            buttons.Add(new TelegramInlineButton(_localization.Get("Telegram.Text.ModelResetButton"), "mdl:reset"));
        }

        var result = await api
            .SendMessageAsync(
                message.ChatId,
                html,
                cancellationToken,
                id => _modelListMessages[message.ChatId] = id,
                buttons)
            .ConfigureAwait(false);

        if (!result.Ok)
        {
            _logger.LogWarning(
                "Die Modellliste konnte nicht gesendet werden ({Code}): {Description}",
                result.ErrorCode,
                result.Description);
        }
    }

    /// <summary>Stores the chosen model as the override of the chat and confirms it.</summary>
    private async Task SelectModelAsync(
        ITelegramBotApi api,
        long chatId,
        string? userName,
        ModelCatalogEntry model,
        CancellationToken cancellationToken)
    {
        var updated = MutateSession(chatId, userName, current => current.ModelOverride = model.Id);

        await ReplyAsync(
            api,
            chatId,
            _localization.Get("Telegram.Text.ModelSelected", TelegramMarkupConverter.Escape(model.Caption)),
            cancellationToken).ConfigureAwait(false);

        _logger.LogInformation(
            "Der Telegram-Chat {ChatId} nutzt jetzt das Modell {Model} in Sitzung {Session}.",
            chatId,
            model.Id,
            updated.Id);
    }

    /// <summary>Reads the catalog of the active provider; <see langword="null"/> means it failed.</summary>
    private async Task<IReadOnlyList<ModelCatalogEntry>?> LoadModelsAsync(CancellationToken cancellationToken)
    {
        if (_models is null)
        {
            return null;
        }

        var result = await _models.GetModelsAsync(cancellationToken).ConfigureAwait(false);

        return result.IsSuccess ? result.Models : null;
    }

    /// <summary>Finds a model by number of the printed list, by id or by display name.</summary>
    private static ModelCatalogEntry? MatchModel(IReadOnlyList<ModelCatalogEntry> models, string argument)
    {
        if (int.TryParse(argument, CultureInfo.InvariantCulture, out var number)
            && number >= 1
            && number <= models.Count)
        {
            return models[number - 1];
        }

        return models.FirstOrDefault(model =>
                   string.Equals(model.Id, argument, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(model.Caption, argument, StringComparison.OrdinalIgnoreCase))
               ?? models.FirstOrDefault(model =>
                   model.Id.Contains(argument, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Shortens a button label; the Bot API rejects overlong captions.</summary>
    private static string ShortenLabel(string label)
        => label.Length <= MaxButtonLabel ? label : string.Concat(label.AsSpan(0, MaxButtonLabel - 1), "…");

    /// <summary>Reads the incoming content, stores it in the session and streams the answer back.</summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="message">Incoming message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task AnswerAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        CancellationToken cancellationToken)
    {
        var content = await ReadContentAsync(api, message, cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(content.Content))
        {
            await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.EmptyMessage"), cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        var userMessage = new ChatMessageModel
        {
            Role = ChatRole.User,
            Content = content.Content,
            AuthorName = message.UserName,
            Timestamp = DateTimeOffset.UtcNow,
            AttachedText = content.AttachedText,
            Attachments = content.Attachments.Count > 0 ? content.Attachments : null,
        };

        var session = MutateSession(message.ChatId, message.UserName, current => current.Messages.Add(userMessage));
        var agent = ApplySessionOverrides(ResolveAgent(session.AgentId), session);

        if (agent is null)
        {
            await ReplyAsync(api, message.ChatId, _localization.Get("Telegram.Text.NoAgent"), cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        var history = session.Messages.ToList();
        var approvalMode = Channel.ToolApprovalMode;
        var approvalContext = new ToolApprovalContext(session.Id, approvalMode);

        using var approvalScope = ToolApprovalChannel.Begin(
            (request, token) => AskApprovalAsync(api, message.ChatId, request, token));

        // Sagt der Kernel-Funktion des Telegram-Moduls, in welchen Chat sie schreiben darf.
        using var runScope = TelegramRunScope.Begin(message.ChatId);

        var answer = new StringBuilder();
        long? messageId = null;
        var lastEdit = DateTimeOffset.MinValue;

        // Bilder, die eine Werkzeugfunktion zurückgibt (z. B. ein Screenshot). Sie gehen an den
        // Benutzer als Foto, denn das Modell antwortet selbst nur mit Text.
        var toolImages = new List<ToolImage>();

        // Der Tipp-Indikator läuft als eigene Schleife: er bleibt damit auch sichtbar,
        // während das Modell noch nichts ausgibt oder auf eine Werkzeug-Freigabe wartet.
        using var typingScope = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var typingTask = RunTypingLoopAsync(api, message.ChatId, typingScope.Token);

        try
        {
            await foreach (var fragment in _kernel
                               .StreamAsync(
                                   history,
                                   agent,
                                   cancellationToken,
                                   approvalContext,
                                   _localization.Get("Telegram.SystemPrompt.Hint"),
                                   toolImages: toolImages)
                               .WithCancellation(cancellationToken)
                               .ConfigureAwait(false))
            {
                if (string.IsNullOrEmpty(fragment.Text))
                {
                    continue;
                }

                answer.Append(fragment.Text);

                var now = DateTimeOffset.UtcNow;

                if (messageId is null)
                {
                    var placeholder = TelegramMarkupConverter.Convert(answer.ToString());
                    long? created = null;

                    await api.SendMessageAsync(
                        message.ChatId,
                        placeholder[0],
                        cancellationToken,
                        id => created = id).ConfigureAwait(false);

                    messageId = created;
                    lastEdit = now;
                }
                else if (now - lastEdit >= EditInterval)
                {
                    await EditAnswerAsync(api, message.ChatId, messageId.Value, answer.ToString(), cancellationToken)
                        .ConfigureAwait(false);

                    lastEdit = now;
                }
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            await FinishInterruptedAsync(api, message.ChatId, _localization.Get("Telegram.Text.Cancelled"), cancellationToken)
                .ConfigureAwait(false);
            return;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Der Agent konnte die Telegram-Nachricht nicht beantworten.");

            await TrySendAsync(api, message.ChatId, _localization.Get("Telegram.Error.Generic", ex.Message), CancellationToken.None)
                .ConfigureAwait(false);
            return;
        }
        finally
        {
            TryCancel(typingScope);
            await typingTask.ConfigureAwait(false);
        }

        var text = answer.ToString().Trim();

        if (text.Length == 0)
        {
            text = _localization.Get("Telegram.Text.EmptyAnswer");
        }

        if (messageId is not null)
        {
            await EditAnswerAsync(api, message.ChatId, messageId.Value, text, CancellationToken.None).ConfigureAwait(false);
        }
        else
        {
            await ReplyAsync(api, message.ChatId, text, CancellationToken.None).ConfigureAwait(false);
        }

        AppendAssistant(session.Id, text);
        Interlocked.Increment(ref _handledMessages);
        ActivityChanged?.Invoke(this, EventArgs.Empty);

        if (toolImages.Count > 0)
        {
            var storedImages = await SendToolImagesAsync(api, message.ChatId, session.Id, toolImages, CancellationToken.None)
                .ConfigureAwait(false);

            if (storedImages.Count > 0)
            {
                AppendMessageAttachments(session.Id, storedImages);
            }
        }

        await SendVoiceAsync(api, message.ChatId, text, cancellationToken).ConfigureAwait(false);
    }

    private async Task FinishInterruptedAsync(
        ITelegramBotApi api,
        long chatId,
        string notice,
        CancellationToken cancellationToken)
    {
        await ReplyAsync(api, chatId, notice, cancellationToken).ConfigureAwait(false);
        Interlocked.Increment(ref _handledMessages);
        ActivityChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Turns a message into session content, downloading and storing its media.</summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="message">Incoming message.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The text of the user message, the text of a sent text file and the stored attachments.</returns>
    private async Task<TelegramContent> ReadContentAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        CancellationToken cancellationToken)
    {
        var attachments = new List<ChatAttachment>();
        var caption = message.EffectiveText;

        if (!message.HasMedia)
        {
            return new TelegramContent(caption ?? string.Empty, null, attachments);
        }

        // Ein Dokument ist entweder ein Bild, eine Audiodatei oder eine Textdatei; die drei Fälle
        // haben unterschiedliche Grenzen und unterschiedliche Ziele im Kernel.
        var isTextFile = !message.IsImage &&
                         !message.IsAudio &&
                         TelegramFileReader.Classify(message.FileName, message.MimeType) == TelegramFileKind.Text;

        var limit = message.IsImage
            ? MaxPhotoBytes
            : isTextFile
                ? TelegramFileReader.MaxTextBytes
                : MaxAudioBytes;

        if (message.FileSize is > 0 && message.FileSize > limit)
        {
            return new TelegramContent(
                _localization.Get("Telegram.Text.MediaTooLarge", limit / (1024 * 1024)),
                null,
                attachments);
        }

        var bytes = await api.DownloadFileAsync(message.FileId!, cancellationToken).ConfigureAwait(false);

        if (bytes is null || bytes.Length == 0)
        {
            return new TelegramContent(_localization.Get("Telegram.Text.MediaUnavailable"), null, attachments);
        }

        if (bytes.Length > limit)
        {
            return new TelegramContent(
                _localization.Get("Telegram.Text.MediaTooLarge", limit / (1024 * 1024)),
                null,
                attachments);
        }

        if (message.IsImage)
        {
            var session = EnsureSession(message.ChatId, message.UserName);
            var fileName = string.IsNullOrWhiteSpace(message.FileName) ? "photo.jpg" : message.FileName!;
            var mimeType = string.IsNullOrWhiteSpace(message.MimeType) ? "image/jpeg" : message.MimeType!;

            using var stream = new MemoryStream(bytes, writable: false);
            var stored = await _attachments
                .SaveAsync(stream, fileName, mimeType, ChatAttachmentKind.Image, session.Id, cancellationToken)
                .ConfigureAwait(false);

            if (stored is not null)
            {
                attachments.Add(stored);
            }

            return new TelegramContent(
                string.IsNullOrWhiteSpace(caption) ? _localization.Get("Telegram.Text.ImageReceived") : caption!,
                null,
                attachments);
        }

        if (isTextFile)
        {
            return ReadTextFile(message, bytes, caption, attachments);
        }

        if (message.IsAudio)
        {
            var transcript = await TranscribeAsync(message, bytes, cancellationToken).ConfigureAwait(false);

            return new TelegramContent(transcript, null, attachments);
        }

        var name = message.FileName;

        return new TelegramContent(
            string.IsNullOrWhiteSpace(name)
                ? _localization.Get("Telegram.Text.MediaUnsupported")
                : _localization.Get("Telegram.Text.FileUnsupported", name!),
            null,
            attachments);
    }

    /// <summary>
    /// Turns a text file sent as a document into prompt content.
    /// </summary>
    /// <param name="message">Incoming message.</param>
    /// <param name="bytes">Already downloaded content of the file.</param>
    /// <param name="caption">Caption the user wrote along with the file, if any.</param>
    /// <param name="attachments">Attachments collected so far.</param>
    /// <returns>The message content: a short notice plus the file text as separate context.</returns>
    /// <remarks>
    /// The content of the file does not go into <c>Content</c>: that field is what the chat bubble
    /// shows, and a sender does not want to read their own file again in the conversation. It
    /// travels as <c>AttachedText</c>, exactly like a file attached on the desktop.
    /// </remarks>
    private TelegramContent ReadTextFile(
        TelegramIncomingMessage message,
        byte[] bytes,
        string? caption,
        List<ChatAttachment> attachments)
    {
        var fileName = string.IsNullOrWhiteSpace(message.FileName) ? "file.txt" : message.FileName!;
        var text = TelegramFileReader.DecodeText(bytes);

        if (text is null)
        {
            _logger.LogWarning("Die Telegram-Datei {FileName} konnte nicht als Text gelesen werden.", fileName);

            return new TelegramContent(
                _localization.Get("Telegram.Text.FileNotReadable", fileName),
                null,
                attachments);
        }

        var block = TelegramFileReader.ComposeBlock(
            _localization.Get("Chat.Attachment.TextHeader"),
            fileName,
            text);

        return new TelegramContent(
            string.IsNullOrWhiteSpace(caption) ? _localization.Get("Telegram.Text.FileReceived", fileName) : caption!,
            block,
            attachments);
    }

    /// <summary>
    /// What one incoming message contributes to the conversation.
    /// </summary>
    /// <param name="Content">What the chat bubble shows and what the model reads as the message.</param>
    /// <param name="AttachedText">Text of a sent text file, kept apart from the typed words.</param>
    /// <param name="Attachments">Files that were stored for the session (pictures).</param>
    private sealed record TelegramContent(
        string Content,
        string? AttachedText,
        List<ChatAttachment> Attachments);

    private async Task<string> TranscribeAsync(
        TelegramIncomingMessage message,
        byte[] bytes,
        CancellationToken cancellationToken)
    {
        if (!_speechRecognition.IsConfigured)
        {
            return _localization.Get("Telegram.Text.TranscriptionNotConfigured");
        }

        var fileName = string.IsNullOrWhiteSpace(message.FileName) ? "voice.ogg" : message.FileName!;

        using var stream = new MemoryStream(bytes, writable: false);
        var transcript = await _speechRecognition
            .TranscribeAsync(stream, fileName, message.LanguageCode, cancellationToken)
            .ConfigureAwait(false);

        if (!transcript.IsSuccess || string.IsNullOrWhiteSpace(transcript.Text))
        {
            _logger.LogWarning(
                "Die Transkription einer Telegram-Sprachnachricht ist fehlgeschlagen: {Reason}",
                transcript.FailureReason);

            return _localization.Get("Telegram.Text.TranscriptionFailed");
        }

        return _localization.Get("Telegram.Text.VoiceNote", transcript.Text.Trim());
    }

    /// <summary>Sends the answer again as a voice note when the setting asks for it.</summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="chatId">Target chat.</param>
    /// <param name="text">Answer text.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task SendVoiceAsync(
        ITelegramBotApi api,
        long chatId,
        string text,
        CancellationToken cancellationToken)
    {
        if (!Channel.ReplyWithVoice || !_speechAudio.IsAvailable)
        {
            return;
        }

        try
        {
            var audio = await _speechAudio.SynthesizeAsync(text, cancellationToken).ConfigureAwait(false);

            if (audio is null || audio.Data.Length == 0)
            {
                return;
            }

            using var stream = new MemoryStream(audio.Data, writable: false);
            var isVoiceNote = audio.MimeType.Contains("ogg", StringComparison.OrdinalIgnoreCase)
                              || audio.FileName.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase);

            if (isVoiceNote)
            {
                await api.SendVoiceAsync(chatId, stream, audio.FileName, null, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await api.SendAudioAsync(chatId, stream, audio.FileName, null, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Falls back to the text answer that was already sent.
            _logger.LogWarning(ex, "Die Sprachantwort konnte nicht gesendet werden.");
        }
    }

    /// <summary>Asks the chat for a tool approval and waits for the button press.</summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="chatId">Target chat.</param>
    /// <param name="request">Pending tool call.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The decision, or <see langword="null"/> when nobody answered in time.</returns>
    private async Task<ToolApprovalChoice?> AskApprovalAsync(
        ITelegramBotApi api,
        long chatId,
        ToolApprovalRequest request,
        CancellationToken cancellationToken)
    {
        var key = Guid.NewGuid().ToString("N")[..16];
        var completion = new TaskCompletionSource<ToolApprovalChoice?>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        _pendingApprovals[key] = completion;

        var arguments = request.Arguments.Length > 500
            ? request.Arguments[..500] + "…"
            : request.Arguments;

        var text = _localization.Get(
            "Telegram.Approval.Prompt",
            TelegramMarkupConverter.Escape(request.FunctionName),
            TelegramMarkupConverter.Escape(arguments));

        var buttons = new List<TelegramInlineButton>
        {
            new(_localization.Get("Telegram.Approval.AllowOnce"), $"ta:{key}:once"),
            new(_localization.Get("Telegram.Approval.AllowSession"), $"ta:{key}:session"),
            new(_localization.Get("Telegram.Approval.AllowAlways"), $"ta:{key}:always"),
            new(_localization.Get("Telegram.Approval.Deny"), $"ta:{key}:deny"),
        };

        long? messageId = null;
        ToolApprovalChoice? decision = null;

        try
        {
            var send = await api.SendMessageAsync(
                chatId,
                text,
                cancellationToken,
                id => messageId = id,
                buttons).ConfigureAwait(false);

            if (!send.Ok)
            {
                _logger.LogWarning("Die Freigabefrage konnte nicht gesendet werden: {Description}", send.Description);
                return null;
            }

            using var timeout = new CancellationTokenSource(ApprovalTimeout);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

            using var registration = linked.Token.Register(
                static state => ((TaskCompletionSource<ToolApprovalChoice?>)state!).TrySetResult(null),
                completion);

            decision = await completion.Task.ConfigureAwait(false);
            return decision;
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        finally
        {
            _pendingApprovals.TryRemove(key, out _);

            if (messageId is not null)
            {
                await TryEditAsync(
                    api,
                    chatId,
                    messageId.Value,
                    DescribeDecision(decision),
                    []).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Turns the answer to an approval question into the text the message shows afterwards. A
    /// plain "done" would leave the user guessing which button was actually recorded.
    /// </summary>
    /// <param name="decision">The answer, or <see langword="null"/> when nobody answered.</param>
    /// <returns>The localized result line.</returns>
    private string DescribeDecision(ToolApprovalChoice? decision) => decision switch
    {
        ToolApprovalChoice.AllowOnce => _localization.Get("Telegram.Approval.Result.Once"),
        ToolApprovalChoice.AllowForSession => _localization.Get("Telegram.Approval.Result.Session"),
        ToolApprovalChoice.AllowAlways => _localization.Get("Telegram.Approval.Result.Always"),
        ToolApprovalChoice.Deny => _localization.Get("Telegram.Approval.Result.Denied"),
        _ => _localization.Get("Telegram.Approval.Result.Timeout"),
    };

    private async Task HandleCallbackAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        CancellationToken cancellationToken)
    {
        var data = message.CallbackData;

        _logger.LogDebug(
            "Der Telegram-Chat {ChatId} hat einen Knopf mit der Nutzlast {Data} gedrückt.",
            message.ChatId,
            data ?? "-");

        if (data?.StartsWith("mdl:", StringComparison.Ordinal) == true)
        {
            await HandleModelCallbackAsync(api, message, data[4..], cancellationToken).ConfigureAwait(false);
            return;
        }

        if (string.IsNullOrWhiteSpace(data) || !data.StartsWith("ta:", StringComparison.Ordinal))
        {
            await api.AnswerCallbackQueryAsync(message.CallbackQueryId!, null, cancellationToken).ConfigureAwait(false);
            return;
        }

        var parts = data.Split(':');

        if (parts.Length != 3)
        {
            await api.AnswerCallbackQueryAsync(message.CallbackQueryId!, null, cancellationToken).ConfigureAwait(false);
            return;
        }

        var key = parts[1];
        var choice = parts[2] switch
        {
            "once" => ToolApprovalChoice.AllowOnce,
            "session" => ToolApprovalChoice.AllowForSession,
            "always" => ToolApprovalChoice.AllowAlways,
            _ => ToolApprovalChoice.Deny,
        };

        var answered = _pendingApprovals.TryGetValue(key, out var completion)
                       && completion is not null
                       && completion.TrySetResult(choice);

        var confirmation = answered
            ? _localization.Get(
                choice == ToolApprovalChoice.AllowAlways
                    ? "Telegram.Approval.RecordedAlways"
                    : "Telegram.Approval.Recorded")
            : _localization.Get("Telegram.Approval.Expired");

        await api.AnswerCallbackQueryAsync(message.CallbackQueryId!, confirmation, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Handles a press on one of the model buttons of the last <c>/model</c> list.</summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="message">The callback query.</param>
    /// <param name="payload">The part after <c>mdl:</c>, either an index or <c>reset</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task HandleModelCallbackAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        string payload,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Der Telegram-Chat {ChatId} hat die Modellauswahl {Payload} gedrückt.",
            message.ChatId,
            payload);

        try
        {
            if (string.Equals(payload, "reset", StringComparison.OrdinalIgnoreCase))
            {
                var reset = MutateSession(message.ChatId, message.UserName, current => current.ModelOverride = null);
                var resetText = _localization.Get("Telegram.Text.ModelReset", DescribeDefaultModel(reset.AgentId));

                await ConfirmModelChoiceAsync(api, message, resetText, cancellationToken).ConfigureAwait(false);

                _logger.LogInformation(
                    "Der Telegram-Chat {ChatId} nutzt wieder das Standardmodell in Sitzung {Session}.",
                    message.ChatId,
                    reset.Id);
                return;
            }

            if (!_modelChoices.TryGetValue(message.ChatId, out var choices)
                || !int.TryParse(payload, CultureInfo.InvariantCulture, out var index)
                || index < 0
                || index >= choices.Count)
            {
                var stale = _localization.Get("Telegram.Text.ModelStale");

                await ConfirmModelChoiceAsync(api, message, stale, cancellationToken).ConfigureAwait(false);
                return;
            }

            var modelId = choices[index];
            var updated = MutateSession(message.ChatId, message.UserName, current => current.ModelOverride = modelId);
            var selectedText = _localization.Get("Telegram.Text.ModelSelected", TelegramMarkupConverter.Escape(modelId));

            await ConfirmModelChoiceAsync(api, message, selectedText, cancellationToken).ConfigureAwait(false);

            _logger.LogInformation(
                "Der Telegram-Chat {ChatId} nutzt jetzt das Modell {Model} in Sitzung {Session}.",
                message.ChatId,
                modelId,
                updated.Id);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // A press must never disappear without a trace: the log carries the reason and the
            // toast tells the user that the choice did not stick.
            _logger.LogError(ex, "Die Modellauswahl im Telegram-Chat {ChatId} ist fehlgeschlagen.", message.ChatId);

            await api.AnswerCallbackQueryAsync(
                message.CallbackQueryId!,
                _localization.Get("Telegram.Text.ModelFailed"),
                cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Reports the result of a model button press three times over: as a toast on the button, inside
    /// the replaced list message and as a normal chat message.
    /// </summary>
    /// <remarks>
    /// A toast alone is easy to miss and the chat would show no sign of the change, so the list is
    /// rewritten with the outcome (and loses its keyboard, which also prevents a stale second press).
    /// </remarks>
    /// <param name="api">Bot API client.</param>
    /// <param name="message">The callback query.</param>
    /// <param name="text">Plain-text confirmation, already localized.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task ConfirmModelChoiceAsync(
        ITelegramBotApi api,
        TelegramIncomingMessage message,
        string text,
        CancellationToken cancellationToken)
    {
        await api.AnswerCallbackQueryAsync(message.CallbackQueryId!, text, cancellationToken)
            .ConfigureAwait(false);

        // The pressed button knows its own message, so an older list is rewritten and not the newest
        // one. Without that id (inline results) the channel falls back to the last list it sent.
        var listMessageId = message.CallbackMessageId;

        if (listMessageId <= 0 && _modelListMessages.TryRemove(message.ChatId, out var remembered))
        {
            listMessageId = remembered;
        }

        if (listMessageId > 0)
        {
            await TryEditAsync(
                api,
                message.ChatId,
                listMessageId,
                $"<i>{TelegramMarkupConverter.Escape(text)}</i>",
                [],
                cancellationToken).ConfigureAwait(false);
        }

        await ReplyAsync(api, message.ChatId, text, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Sends a markdown answer, split into as many messages as the length limit requires.</summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="chatId">Target chat.</param>
    /// <param name="markdown">Answer in markdown.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task ReplyAsync(
        ITelegramBotApi api,
        long chatId,
        string markdown,
        CancellationToken cancellationToken)
    {
        foreach (var chunk in TelegramMarkupConverter.Convert(markdown))
        {
            var result = await api.SendMessageAsync(chatId, chunk, cancellationToken).ConfigureAwait(false);

            if (!result.Ok)
            {
                _logger.LogWarning(
                    "Eine Telegram-Nachricht konnte nicht gesendet werden ({Code}): {Description}",
                    result.ErrorCode,
                    result.Description);
            }
        }
    }

    private async Task EditAnswerAsync(
        ITelegramBotApi api,
        long chatId,
        long messageId,
        string markdown,
        CancellationToken cancellationToken)
    {
        var chunks = TelegramMarkupConverter.Convert(markdown);

        await TryEditAsync(api, chatId, messageId, chunks[0], cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        for (var index = 1; index < chunks.Count; index++)
        {
            await api.SendMessageAsync(chatId, chunks[index], cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task TryEditAsync(
        ITelegramBotApi api,
        long chatId,
        long messageId,
        string html,
        IReadOnlyList<TelegramInlineButton>? buttons = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = await api
                .EditMessageTextAsync(chatId, messageId, html, cancellationToken, buttons)
                .ConfigureAwait(false);

            if (!result.Ok && result.Description?.Contains("not modified", StringComparison.OrdinalIgnoreCase) != true)
            {
                _logger.LogDebug(
                    "Eine Telegram-Nachricht konnte nicht bearbeitet werden ({Code}): {Description}",
                    result.ErrorCode,
                    result.Description);
            }
        }
        catch (OperationCanceledException)
        {
            // Ignored: an aborted stream ends here.
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Eine Telegram-Nachricht konnte nicht bearbeitet werden.");
        }
    }

    private async Task TrySendAsync(
        ITelegramBotApi api,
        long chatId,
        string markdown,
        CancellationToken cancellationToken)
    {
        try
        {
            await ReplyAsync(api, chatId, markdown, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Ignored.
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Eine Hinweisnachricht konnte nicht gesendet werden.");
        }
    }

    private async Task TryChatActionAsync(
        ITelegramBotApi api,
        long chatId,
        string action,
        CancellationToken cancellationToken)
    {
        try
        {
            await api.SendChatActionAsync(chatId, action, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "Der Tipp-Indikator konnte nicht gesetzt werden.");
        }
    }

    /// <summary>
    /// Keeps the "typing …" indicator alive until <paramref name="cancellationToken"/> is cancelled.
    /// </summary>
    /// <remarks>
    /// Telegram hides the indicator after five seconds, so it has to be renewed while the model is
    /// still silent – for example during reasoning, long tool calls or an open approval dialog.
    /// </remarks>
    private async Task RunTypingLoopAsync(
        ITelegramBotApi api,
        long chatId,
        CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await TryChatActionAsync(api, chatId, "typing", cancellationToken).ConfigureAwait(false);
                await Task.Delay(TypingInterval, cancellationToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            // The answer is done or the run was stopped.
        }
    }

    private string BuildWelcomeText()
    {
        var identity = Identity;

        return _localization.Get(
            "Telegram.Text.Welcome",
            identity is null ? _localization.Get("Telegram.Text.Welcome.NoIdentity") : TelegramMarkupConverter.Escape(identity.Handle));
    }

    private string BuildHelpText() => _localization.Get("Telegram.Text.Help");

    private string BuildWhoAmIText(TelegramIncomingMessage message)
        => _localization.Get(
            "Telegram.Text.WhoAmI",
            message.ChatId.ToString(CultureInfo.InvariantCulture),
            message.UserId.ToString(CultureInfo.InvariantCulture),
            TelegramMarkupConverter.Escape(message.UserName ?? "-"));

    private string BuildStatusText(long chatId)
    {
        var channel = Channel;
        var session = FindSession(chatId);

        return _localization.Get(
            "Telegram.Text.Status",
            State.ToString(),
            DescribeAgent(session?.AgentId),
            session is null ? "0" : session.Messages.Count.ToString(CultureInfo.InvariantCulture),
            channel.ToolApprovalMode.ToString());
    }

    private string DescribeAgent(string? agentId)
    {
        if (string.IsNullOrWhiteSpace(agentId))
        {
            return _localization.Get("Telegram.Text.ActiveAgent");
        }

        var agent = _agents.Load().FirstOrDefault(candidate =>
            string.Equals(candidate.Id, agentId, StringComparison.OrdinalIgnoreCase));

        return agent is null ? agentId! : agent.Name;
    }

    /// <summary>
    /// Applies the per-chat model and reasoning choices to the agent the chat is bound to.
    /// </summary>
    /// <remarks>
    /// A session may keep its own model (<see cref="ChatSession.ModelOverride"/>, set with
    /// <c>/model</c>) without changing the agent for everybody else. The clone mirrors what the chat
    /// view model does for the desktop session, so both surfaces behave the same.
    /// </remarks>
    /// <param name="agent">Resolved agent, may be <see langword="null"/>.</param>
    /// <param name="session">Session of the chat.</param>
    /// <returns>The agent with the overrides applied, or <see langword="null"/>.</returns>
    private static AgentConfig? ApplySessionOverrides(AgentConfig? agent, ChatSession session)
    {
        if (agent is null)
        {
            return null;
        }

        var modelOverride = session.ModelOverride;
        var reasoningOverride = session.ReasoningEffortOverride;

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

    /// <summary>Names the model an agent would use, for the "current model" line of the list.</summary>
    private string DescribeDefaultModel(string? agentId)
    {
        var agent = ResolveAgent(agentId);

        return string.IsNullOrWhiteSpace(agent?.Model)
            ? _localization.Get("Telegram.Text.ModelDefault")
            : agent!.Model!;
    }

    private AgentConfig? ResolveAgent(string? agentId)    {
        var agents = _agents.Load();
        var preferred = string.IsNullOrWhiteSpace(agentId) ? Channel.AgentId : agentId;

        if (!string.IsNullOrWhiteSpace(preferred))
        {
            var match = agents.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, preferred, StringComparison.OrdinalIgnoreCase)
                || string.Equals(candidate.Name, preferred, StringComparison.OrdinalIgnoreCase));

            if (match is not null)
            {
                return match;
            }
        }

        return agents.Count > 0 ? agents[0] : null;
    }

    private ChatSession? FindSession(long chatId)
    {
        var expected = chatId.ToString(CultureInfo.InvariantCulture);

        lock (_sessionLock)
        {
            var document = _sessions.Load();
            return document.Sessions.FirstOrDefault(candidate =>
                string.Equals(candidate.TelegramChatId, expected, StringComparison.Ordinal));
        }
    }

    private ChatSession EnsureSession(long chatId, string? userName)
    {
        ChatSession session;

        lock (_sessionLock)
        {
            session = FindSessionLocked(chatId, userName);
        }

        return session;
    }

    private ChatSession FindSessionLocked(long chatId, string? userName)
    {
        var expected = chatId.ToString(CultureInfo.InvariantCulture);
        var document = _sessions.Load();
        var existing = document.Sessions.FirstOrDefault(candidate =>
            string.Equals(candidate.TelegramChatId, expected, StringComparison.Ordinal));

        if (existing is not null)
        {
            return existing;
        }

        var channel = Channel;
        var preferred = string.IsNullOrWhiteSpace(channel.AgentId) ? ResolveAgent(null)?.Id : channel.AgentId;

        var created = ChatSession.CreateEmpty(preferred);
        created.TelegramChatId = expected;
        created.Title = string.IsNullOrWhiteSpace(userName)
            ? _localization.Get("Telegram.Session.DefaultTitle")
            : userName!;
        created.HasCustomTitle = true;
        created.ToolApprovalMode = channel.ToolApprovalMode;

        document.Sessions.Add(created);
        document.ActiveSessionId ??= created.Id;
        _sessions.Save(document);

        return created;
    }

    private ChatSession ResetSession(long chatId, string? userName)
    {
        lock (_sessionLock)
        {
            var expected = chatId.ToString(CultureInfo.InvariantCulture);
            var document = _sessions.Load();
            var existing = document.Sessions.FirstOrDefault(candidate =>
                string.Equals(candidate.TelegramChatId, expected, StringComparison.Ordinal));

            if (existing is not null)
            {
                existing.TelegramChatId = null;
                existing.Touch();
            }

            return FindSessionLocked(chatId, userName);
        }
    }

    private ChatSession MutateSession(long chatId, string? userName, Action<ChatSession> mutation)
    {
        lock (_sessionLock)
        {
            var expected = chatId.ToString(CultureInfo.InvariantCulture);
            var document = _sessions.Load();
            var session = document.Sessions.FirstOrDefault(candidate =>
                              string.Equals(candidate.TelegramChatId, expected, StringComparison.Ordinal))
                          ?? FindSessionLocked(chatId, userName);

            mutation(session);
            session.Touch();
            _sessions.Save(document);

            return session;
        }
    }

    private void AppendAssistant(string sessionId, string text)
    {        lock (_sessionLock)
        {
            var document = _sessions.Load();
            var session = document.Sessions.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, sessionId, StringComparison.Ordinal));

            if (session is null)
            {
                return;
            }

            session.Messages.Add(new ChatMessageModel
            {
                Role = ChatRole.Assistant,
                Content = text,
                Timestamp = DateTimeOffset.UtcNow,
            });

            session.Touch();
            _sessions.Save(document);
        }
    }

    /// <summary>
    /// Sends the pictures a tool returned (for example a screenshot) to the chat and stores them, so
    /// the conversation keeps them for later turns.
    /// </summary>
    /// <param name="api">Bot API client.</param>
    /// <param name="chatId">Chat the user is talking in.</param>
    /// <param name="sessionId">Session the answer belongs to.</param>
    /// <param name="images">Pictures returned by the tools of this request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The attachments that were stored successfully.</returns>
    private async Task<List<ChatAttachment>> SendToolImagesAsync(
        ITelegramBotApi api,
        long chatId,
        string sessionId,
        IReadOnlyList<ToolImage> images,
        CancellationToken cancellationToken)
    {
        var stored = new List<ChatAttachment>(images.Count);

        foreach (var image in images)
        {
            var fileName = string.IsNullOrWhiteSpace(image.FileName) ? "image.png" : image.FileName!;

            try
            {
                using var upload = new MemoryStream(image.Data, writable: false);

                var result = await api
                    .SendPhotoAsync(chatId, upload, fileName, caption: null, cancellationToken)
                    .ConfigureAwait(false);

                if (!result.Ok)
                {
                    _logger.LogWarning(
                        "Telegram konnte das Bild {FileName} nicht senden: {Code} {Description}",
                        fileName,
                        result.ErrorCode,
                        result.Description);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Ein nicht übertragbares Bild darf die bereits gesendete Antwort nicht entwerten.
                _logger.LogWarning(ex, "Telegram konnte das Bild {FileName} nicht senden.", fileName);
            }

            using var storage = new MemoryStream(image.Data, writable: false);
            var attachment = await _attachments
                .SaveAsync(storage, fileName, image.MimeType, ChatAttachmentKind.Image, sessionId, cancellationToken)
                .ConfigureAwait(false);

            if (attachment is not null)
            {
                stored.Add(attachment);
            }
        }

        return stored;
    }

    /// <summary>Hangs the stored pictures onto the last answer so the history stays complete.</summary>
    /// <param name="sessionId">Session that holds the answer.</param>
    /// <param name="attachments">The stored pictures.</param>
    private void AppendMessageAttachments(string sessionId, List<ChatAttachment> attachments)
    {
        lock (_sessionLock)
        {
            var document = _sessions.Load();
            var session = document.Sessions.FirstOrDefault(candidate =>
                string.Equals(candidate.Id, sessionId, StringComparison.Ordinal));

            var answer = session?.Messages.LastOrDefault(message => message.Role == ChatRole.Assistant);

            if (answer is null)
            {
                return;
            }

            answer.Attachments = answer.Attachments is { Count: > 0 } existing
                ? [.. existing, .. attachments]
                : attachments;

            session!.Touch();
            _sessions.Save(document);
        }
    }

    private void SetState(TelegramBridgeState state, string? error)
    {
        bool changed;

        lock (_stateLock)
        {
            changed = _state != state;
            _state = state;
            _lastError = error;
        }

        if (changed)
        {
            StateChanged?.Invoke(this, state);
        }
    }

    private void SetStateLocked(TelegramBridgeState state, string? error)
    {
        _state = state;
        _lastError = error;
    }

    private void SetError(string message)
    {
        lock (_stateLock)
        {
            _lastError = message;
        }
    }

    private static void TryCancel(CancellationTokenSource source)
    {
        try
        {
            source.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Already gone.
        }
    }
}
