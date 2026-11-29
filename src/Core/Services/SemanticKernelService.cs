using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Builds the Semantic Kernel from the active provider profile and executes chat calls. Every
/// provider this app supports (LM Studio, Ollama, OpenRouter, any OpenAI-compatible endpoint)
/// speaks the same protocol, so one connector covers all of them — only endpoint, key, model and
/// headers differ, and all four come from the profile.
/// </summary>
/// <remarks>
/// The kernel is created lazily so startup time and settings stay decoupled. Reuse is keyed on the
/// profile fingerprint, which is why switching providers or editing the endpoint takes effect
/// without restarting the app.
/// </remarks>
public sealed class SemanticKernelService : ISemanticKernelService, IDisposable
{
    /// <summary>
    /// How often a single request may answer with a written-out tool call before the text is
    /// accepted as the answer. A loop of its own would be worse: a model that keeps repeating the
    /// same call would never stop.
    /// </summary>
    private const int MaxTextualToolCallRounds = 3;

    private readonly IAppSettingsService _settings;
    private readonly IModelProviderCatalog _providers;
    private readonly ILogger<SemanticKernelService>? _logger;
    private readonly IFunctionInvocationFilter? _toolApprovalFilter;
    private readonly IModelMetadataSource? _metadata;
    private readonly IChatAttachmentStore? _attachments;
    private readonly ILocalizationService? _localization;
    private readonly IOcrService? _ocr;
    private readonly IBarcodeService? _barcode;
    private readonly IUsageLog? _usageLog;
    private readonly IToolCallLog? _toolCallLog;
    private readonly IAgentSelfConfigContext? _agentSelfConfigContext;
    private readonly BarcodeTextFormatter _barcodeFormatter;
    private readonly List<KernelPlugin> _plugins = [];
    private readonly Lock _sync = new();

    private Kernel? _kernel;
    private string? _kernelFingerprint;
    private HttpClient? _kernelHttpClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="SemanticKernelService"/> class and derives the
    /// provider catalog from the settings. Convenience overload for hosts and tests that do not
    /// build a service container; the container registers the shared catalog instead.
    /// </summary>
    /// <param name="settings">Supplies the provider profiles and the generation defaults.</param>
    /// <param name="logger">Optional logger.</param>
    public SemanticKernelService(
        IAppSettingsService settings,
        ILogger<SemanticKernelService>? logger = null)
        : this(settings, new ModelProviderCatalog(settings), logger)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SemanticKernelService"/> class.</summary>
    /// <param name="settings">Supplies the provider profiles and the generation defaults.</param>
    /// <param name="providers">Supplies the active provider profile.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="functionInvocationFilter">
    /// Optional filter that runs around every function call. The chat host passes the tool approval
    /// filter here; without it tools always run immediately.
    /// </param>
    /// <param name="metadata">
    /// Optional capability source. Without it an attached picture is described in words instead of
    /// being sent to the model, because nothing can tell whether the model reads images at all.
    /// </param>
    /// <param name="attachments">
    /// Optional attachment store. It resolves the file of a picture that travels with a message.
    /// </param>
    /// <param name="localization">
    /// Optional localization. Used for the placeholder that replaces a picture the model cannot read.
    /// </param>
    /// <param name="ocr">
    /// Optional text recognition. Lets a model without vision answer questions about a sent picture
    /// without the host knowing any engine of its own.
    /// </param>
    /// <param name="barcode">
    /// Optional barcode decoder. A QR code on a sent picture is decoded and appended as text for
    /// every model, because reading the modules of a code is not something a vision model does.
    /// </param>
    /// <param name="usageLog">
    /// Optional log of the reported token usage. Without it the request still answers, it just
    /// leaves no entry that a later cost report could read.
    /// </param>
    /// <param name="toolCallLog">
    /// Optional developer log of every tool call with its raw payloads, filled by the activity
    /// capture filter that the kernel installs.
    /// </param>
    public SemanticKernelService(
        IAppSettingsService settings,
        IModelProviderCatalog providers,
        ILogger<SemanticKernelService>? logger = null,
        IFunctionInvocationFilter? functionInvocationFilter = null,
        IModelMetadataSource? metadata = null,
        IChatAttachmentStore? attachments = null,
        ILocalizationService? localization = null,
        IOcrService? ocr = null,
        IBarcodeService? barcode = null,
        IUsageLog? usageLog = null,
        IToolCallLog? toolCallLog = null,
        IAgentSelfConfigContext? agentSelfConfigContext = null)
    {
        _settings = settings;
        _providers = providers;
        _logger = logger;
        _toolApprovalFilter = functionInvocationFilter;
        _metadata = metadata;
        _attachments = attachments;
        _localization = localization;
        _ocr = ocr;
        _barcode = barcode;
        _usageLog = usageLog;
        _toolCallLog = toolCallLog;
        _agentSelfConfigContext = agentSelfConfigContext;
        _barcodeFormatter = new BarcodeTextFormatter(localization);

        // A profile switch must not be hidden behind a stale kernel, and the service cannot know
        // whether the fingerprint changed without being told.
        _providers.Changed += OnProvidersChanged;
    }

    public IReadOnlyList<string> RegisteredPlugins
    {
        get
        {
            lock (_sync)
            {
                return _plugins.Select(static p => p.Name).ToList();
            }
        }
    }

    public IReadOnlyList<ToolCatalogEntry> RegisteredTools
    {
        get
        {
            lock (_sync)
            {
                var tools = new List<ToolCatalogEntry>();

                foreach (var plugin in _plugins)
                {
                    foreach (var function in plugin)
                    {
                        // The approval filter builds the same name from the metadata, so the catalog
                        // must not fall back to the plugin instance name on its own.
                        var pluginName = string.IsNullOrWhiteSpace(function.Metadata.PluginName)
                            ? plugin.Name
                            : function.Metadata.PluginName;

                        var name = string.IsNullOrWhiteSpace(pluginName)
                            ? function.Name
                            : $"{pluginName}.{function.Name}";

                        tools.Add(new ToolCatalogEntry(
                            name,
                            pluginName ?? string.Empty,
                            function.Description ?? string.Empty,
                            ToolSafety.IsReadOnly(name)));
                    }
                }

                tools.Sort(static (left, right) =>
                    string.Compare(left.FunctionName, right.FunctionName, StringComparison.OrdinalIgnoreCase));

                return tools;
            }
        }
    }

    public void RegisterPlugin(object plugin, string? pluginName = null)
    {
        ArgumentNullException.ThrowIfNull(plugin);

        var name = string.IsNullOrWhiteSpace(pluginName)
            ? plugin.GetType().Name
            : pluginName!;

        // Wrapped once so the kernel can be rebuilt from the same plugin instances later; the
        // functions are surfaced through the plugin's metadata, not by reflecting the object again.
        RegisterKernelPlugin(KernelPluginFactory.CreateFromObject(plugin, name));
    }

    public void RegisterKernelPlugin(KernelPlugin plugin)
    {
        ArgumentNullException.ThrowIfNull(plugin);

        lock (_sync)
        {
            _plugins.RemoveAll(p => string.Equals(p.Name, plugin.Name, StringComparison.OrdinalIgnoreCase));
            _plugins.Add(plugin);

            if (_kernel is { } kernel)
            {
                // KernelPluginCollection rejects a duplicate name, so an unload/reload cycle has
                // to drop the previous entry before the new one is added.
                RemoveKernelPlugin(kernel, plugin.Name);
                kernel.Plugins.Add(plugin);
            }
        }
    }

    public bool UnregisterPlugin(string pluginName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginName);

        lock (_sync)
        {
            var removed = _plugins.RemoveAll(
                p => string.Equals(p.Name, pluginName, StringComparison.OrdinalIgnoreCase)) > 0;

            if (_kernel is { } kernel && RemoveKernelPlugin(kernel, pluginName))
            {
                removed = true;
            }

            return removed;
        }
    }

    public async Task<string> SendAsync(
        IEnumerable<ChatMessageModel> history,
        AgentConfig? agent = null,
        CancellationToken cancellationToken = default,
        ToolApprovalContext? approvalContext = null,
        string? systemHint = null,
        TodoList? todoList = null,
        ICollection<ToolImage>? toolImages = null,
        Action<ToolActivity>? toolObserver = null)
    {
        using var subagentScope = SubagentRunScope.Begin(
            agent?.MaxSubagentsPerAnswer ?? 5);
        using var agentScope = _agentSelfConfigContext?.BeginScope(
            agent,
            approvalContext?.SessionId);
        var kernel = GetKernel();
        var chat = await BuildChatHistoryAsync(history, agent, systemHint, cancellationToken).ConfigureAwait(false);
        var executionSettings = CreateExecutionSettings(kernel, agent);
        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        // The filter hangs off the kernel, so the approval mode travels with the call instead of
        // with the kernel: two parallel requests must not share one answer. The task list travels
        // the same way, so a tool call of this request cannot land in another conversation.
        using var approvalScope = ToolApprovalScope.Begin(approvalContext);
        using var todoScope = TodoScope.Begin(todoList);
        using var imageScope = ToolImageScope.Begin(toolImages);
        using var activityScope = ToolActivityScope.Begin(toolObserver);

        // Tools must know what the answering model can do, not what the profile model can do.
        using var visionScope = ModelVisionScope.Begin(SupportsVision(ResolveAnswerModel(agent)));

        for (var round = 0; ; round++)
        {
            var response = await chatService
                .GetChatMessageContentAsync(chat, executionSettings, kernel, cancellationToken)
                .ConfigureAwait(false);

            // Every round is its own request against the provider, so each one leaves its own
            // entry in the usage log instead of one blended number for the whole answer.
            RecordUsage(agent, approvalContext, TokenUsageReader.Read(response.Metadata));

            var content = response.Content ?? string.Empty;

            if (round >= MaxTextualToolCallRounds
                || !TextualToolCallParser.TryParse(content, out var call)
                || call is null
                || !await TryRunTextualToolCallAsync(kernel, chat, call, cancellationToken).ConfigureAwait(false))
            {
                return content;
            }
        }
    }

    public async IAsyncEnumerable<ChatStreamFragment> StreamAsync(
        IEnumerable<ChatMessageModel> history,
        AgentConfig? agent = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default,
        ToolApprovalContext? approvalContext = null,
        string? systemHint = null,
        TodoList? todoList = null,
        ICollection<ToolImage>? toolImages = null,
        Action<ToolActivity>? toolObserver = null)
    {
        using var subagentScope = SubagentRunScope.Begin(
            agent?.MaxSubagentsPerAnswer ?? 5);
        using var agentScope = _agentSelfConfigContext?.BeginScope(
            agent,
            approvalContext?.SessionId);
        var kernel = GetKernel();
        var chat = await BuildChatHistoryAsync(history, agent, systemHint, cancellationToken).ConfigureAwait(false);
        var executionSettings = CreateExecutionSettings(kernel, agent);
        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        // Answer text and reasoning arrive from two different layers (the parsed chunks and the
        // transport tap), so they are merged into one sequence for the caller. Without the channel
        // the reasoning would only be visible after the answer was complete.
        var channel = Channel.CreateUnbounded<ChatStreamFragment>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = true });

        using var producerCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        async Task ProduceAsync()
        {
            try
            {
                using var approvalScope = ToolApprovalScope.Begin(approvalContext);

                using var todoScope = TodoScope.Begin(todoList);

                using var imageScope = ToolImageScope.Begin(toolImages);

                using var activityScope = ToolActivityScope.Begin(toolObserver);

                // Tools must know what the answering model can do, not what the profile model can do.
                using var visionScope = ModelVisionScope.Begin(SupportsVision(ResolveAnswerModel(agent)));

                using var scope = ReasoningSinkScope.Begin(
                    fragment => channel.Writer.TryWrite(new ChatStreamFragment(Reasoning: fragment)));

                for (var round = 0; ; round++)
                {
                    // The first characters decide whether the answer is a written-out tool call, so
                    // they are held back until that is settled - the user must not see raw JSON for
                    // a moment before the tool runs.
                    var held = new StringBuilder();
                    var holding = true;
                    ChatTokenUsage? roundUsage = null;

                    await foreach (var chunk in chatService
                                       .GetStreamingChatMessageContentsAsync(
                                           chat, executionSettings, kernel, producerCancellation.Token)
                                       .ConfigureAwait(false))
                    {
                        if (!string.IsNullOrEmpty(chunk.Content))
                        {
                            if (!holding)
                            {
                                channel.Writer.TryWrite(new ChatStreamFragment(Text: chunk.Content!));
                            }
                            else
                            {
                                held.Append(chunk.Content);

                                var soFar = held.ToString();

                                if (!TextualToolCallParser.TryParse(soFar, out _)
                                    && !TextualToolCallParser.CouldStillBecomeToolCall(soFar))
                                {
                                    holding = false;
                                    channel.Writer.TryWrite(new ChatStreamFragment(Text: soFar));
                                    held.Clear();
                                }
                            }
                        }

                        // Providers put the usage block on the last chunk only, and some skip it
                        // entirely. A missing block stays missing - the caller then shows no price
                        // instead of a made-up one.
                        if (TokenUsageReader.Read(chunk.Metadata) is { } usage)
                        {
                            roundUsage = ChatTokenUsage.Add(roundUsage, usage);
                            channel.Writer.TryWrite(new ChatStreamFragment(Usage: usage));
                        }
                    }

                    RecordUsage(agent, approvalContext, roundUsage);

                    if (!holding)
                    {
                        break;
                    }

                    var answer = held.ToString();

                    if (round < MaxTextualToolCallRounds
                        && TextualToolCallParser.TryParse(answer, out var call)
                        && call is not null
                        && await TryRunTextualToolCallAsync(kernel, chat, call, producerCancellation.Token)
                            .ConfigureAwait(false))
                    {
                        continue;
                    }

                    if (answer.Length > 0)
                    {
                        channel.Writer.TryWrite(new ChatStreamFragment(Text: answer));
                    }

                    break;
                }

                channel.Writer.TryComplete();
            }
            catch (Exception exception)
            {
                // Rethrown on the consumer side, where the caller's catch blocks are.
                channel.Writer.TryComplete(exception);
            }
        }

        // Deliberately not awaited: the producer only finishes after the consumer drained the
        // channel, and it reports its result through the channel itself.
        _ = ProduceAsync();

        try
        {
            await foreach (var fragment in channel.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return fragment;
            }
        }
        finally
        {
            await producerCancellation.CancelAsync().ConfigureAwait(false);
        }
    }

    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var chat = new ChatHistory();
            chat.AddUserMessage("ping");

            var chatService = GetKernel().GetRequiredService<IChatCompletionService>();
            var settings = new OpenAIPromptExecutionSettings { MaxTokens = 8, Temperature = 0 };

            await chatService.GetChatMessageContentAsync(chat, settings, GetKernel(), cancellationToken)
                .ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogWarning(ex, "Connection test against the LLM endpoint failed.");
            return false;
        }
    }

    /// <summary>Discards the kernel so changed settings apply on the next call.</summary>
    public void ResetKernel()
    {
        lock (_sync)
        {
            DiscardKernel();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _providers.Changed -= OnProvidersChanged;

        lock (_sync)
        {
            DiscardKernel();
        }
    }

    private void OnProvidersChanged(object? sender, ModelProviderChangedEventArgs e) => ResetKernel();

    private void DiscardKernel()
    {
        _kernel = null;
        _kernelFingerprint = null;
        _kernelHttpClient?.Dispose();
        _kernelHttpClient = null;
    }

    private Kernel GetKernel()
    {
        lock (_sync)
        {
            var profile = _providers.ActiveProfile;
            var fingerprint = profile.Fingerprint;

            if (_kernel is not null && string.Equals(_kernelFingerprint, fingerprint, StringComparison.Ordinal))
            {
                return _kernel;
            }

            if (!profile.TryGetEndpointUri(out var endpoint))
            {
                throw new InvalidOperationException(
                    $"Model provider '{profile.DisplayNameOrKind}' has no usable endpoint (configured: '{profile.Endpoint}').");
            }

            // The connector exposes no header hook, so provider headers ride on a dedicated client.
            // It is rebuilt per fingerprint because DefaultRequestHeaders is frozen after the first
            // request.
            DiscardKernel();
            _kernelHttpClient = CreateHttpClient(profile);

            var builder = Kernel.CreateBuilder();

            builder.AddOpenAIChatCompletion(
                modelId: profile.EffectiveModel,
                endpoint: endpoint,
                apiKey: profile.EffectiveApiKey,
                httpClient: _kernelHttpClient);

            // Registered on the builder, so the filters are in place before the kernel is built.
            // The order is the invocation order: the activity filter only observes and reports the
            // call, the approval filter then decides whether the tool runs at all, and the image
            // filter finally sees the result the tool produced.
            builder.Services.AddSingleton<IFunctionInvocationFilter>(new ToolActivityCaptureFilter(_toolCallLog));

            if (_toolApprovalFilter is not null)
            {
                builder.Services.AddSingleton(_toolApprovalFilter);
            }

            builder.Services.AddSingleton<IFunctionInvocationFilter>(new ToolImageCaptureFilter());

            var kernel = builder.Build();

            foreach (var plugin in _plugins)
            {
                kernel.Plugins.Add(plugin);
            }

            _kernel = kernel;
            _kernelFingerprint = fingerprint;

            _logger?.LogInformation(
                "Kernel built for provider '{ProviderKind}' at {Endpoint} with model '{Model}'.",
                profile.Kind,
                endpoint,
                profile.EffectiveModel);

            return kernel;
        }
    }

    private static HttpClient CreateHttpClient(ModelProviderProfile profile)
    {
        // The reasoning tap sits in the same client: the connector neither exposes the raw stream
        // nor surfaces the reasoning deltas of a thinking model.
        var handler = new ReasoningCaptureHandler { InnerHandler = new HttpClientHandler() };
        var client = new HttpClient(handler);

        foreach (var (name, value) in profile.GetEffectiveHeaders())
        {
            client.DefaultRequestHeaders.TryAddWithoutValidation(name, value);
        }

        return client;
    }

    /// <summary>
    /// Removes the plugin registered under <paramref name="name"/> from the kernel. The collection
    /// only removes by instance, so the plugin is looked up by name first.
    /// </summary>
    private static bool RemoveKernelPlugin(Kernel kernel, string name)
    {
        if (!kernel.Plugins.TryGetPlugin(name, out var existing) || existing is null)
        {
            return false;
        }

        return kernel.Plugins.Remove(existing);
    }

    private OpenAIPromptExecutionSettings CreateExecutionSettings(Kernel kernel, AgentConfig? agent)
    {
        var settings = _settings.Current;

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            Temperature = agent?.Temperature ?? settings.Temperature,
            FunctionChoiceBehavior = CreateFunctionChoiceBehavior(kernel, agent),
        };

        if (agent is not null)
        {
            // An empty model keeps the globally configured one, so a partly filled-in
            // agent still produces a working request.
            if (!string.IsNullOrWhiteSpace(agent.Model))
            {
                executionSettings.ModelId = agent.Model.Trim();
            }

            if (agent.MaxTokens is > 0)
            {
                executionSettings.MaxTokens = agent.MaxTokens;
            }
        }

        ApplyReasoningEffort(executionSettings, agent?.ReasoningEffort ?? ReasoningEffortLevel.Default);
        return executionSettings;
    }

    /// <summary>
    /// Puts the chosen reasoning effort on the request. The value is only sent when the active
    /// provider forwards <c>reasoning_effort</c>; otherwise the request stays untouched and the
    /// mismatch is logged, because a silently dropped setting would look like a working one.
    /// </summary>
    /// <param name="executionSettings">Settings that are about to be sent.</param>
    /// <param name="level">Level chosen for the agent or its session.</param>
    private void ApplyReasoningEffort(
        OpenAIPromptExecutionSettings executionSettings,
        ReasoningEffortLevel level)
    {
        var kind = _providers.ActiveProfile.Kind;

        if (!ReasoningEffortPolicy.SendsValue(level))
        {
            // Default and Off both leave the field out; the provider decides what thinking means.
            return;
        }

        if (ReasoningEffortPolicy.IsUnsupported(level, kind))
        {
            _logger?.LogWarning(
                "Reasoning effort '{Level}' is not supported by provider '{Provider}'; the request is sent without reasoning_effort.",
                level,
                kind);

            return;
        }

        var wireValue = ReasoningEffortPolicy.ResolveWireValue(level, kind);
        if (wireValue is null)
        {
            return;
        }

        executionSettings.ReasoningEffort = wireValue;
        _logger?.LogInformation(
            "Request uses reasoning effort '{Level}' ('{WireValue}') for provider '{Provider}'.",
            level,
            wireValue,
            kind);
    }

    /// <summary>
    /// Restricts the automatically invoked plugins to the ones enabled on the agent.
    /// Without an agent, or with an agent that enables none, every registered plugin stays available.
    /// </summary>
    private static FunctionChoiceBehavior CreateFunctionChoiceBehavior(Kernel kernel, AgentConfig? agent)
    {
            // Nothing to enumerate when the agent may use every plugin anyway.
            if (agent is null
                || (agent.EnabledPlugins.Count == 0 && SubagentLimits.AllowsDelegation(agent)))
        {
            return FunctionChoiceBehavior.Auto(autoInvoke: true);
        }

        var functions = new List<KernelFunction>();

        foreach (var plugin in kernel.Plugins)
        {
                if (AgentFunctionSelector.IsPluginVisible(plugin.Name, agent))
            {
                functions.AddRange(plugin);
            }
        }

        return functions.Count == 0
            ? FunctionChoiceBehavior.Auto(autoInvoke: true)
            : FunctionChoiceBehavior.Auto(functions, autoInvoke: true);
    }

    private async Task<ChatHistory> BuildChatHistoryAsync(
        IEnumerable<ChatMessageModel> messages,
        AgentConfig? agent,
        string? systemHint = null,
        CancellationToken cancellationToken = default)
    {
        var history = new ChatHistory();

        // A picture may only be handed over when the model that answers reads images, and the
        // answer can come from an agent or from a model chosen for the session - not from the
        // profile. Asking the profile would describe every picture to a vision model the moment
        // the user picks one in the chooser.
        var answerModel = ResolveAnswerModel(agent);

        foreach (var message in messages)
        {
            switch (message.Role)
            {
                case ChatRole.System:
                    history.AddSystemMessage(message.Content);
                    break;
                case ChatRole.Assistant:
                    history.AddAssistantMessage(message.Content);
                    break;
                case ChatRole.Tool:
                    history.Add(new ChatMessageContent(AuthorRole.Tool, message.Content));
                    break;
                default:
                    await AddUserMessageAsync(history, message, answerModel, cancellationToken)
                        .ConfigureAwait(false);
                    break;
            }
        }

        // The user's global instructions apply to every agent and therefore lead the conversation.
        // An explicitly supplied system message keeps its role as the caller's own framing, which
        // is why the agent prompt steps back in that case - the global block does not, it is not
        // part of the agent.
        var hasExplicitSystemMessage = history.Any(static message => message.Role == AuthorRole.System);

        var prompts = SystemPromptComposer.Compose(
            _settings.Current.GlobalSystemPrompt,
            agent?.SystemPrompt,
            hasExplicitSystemMessage);

        for (var index = prompts.Count - 1; index >= 0; index--)
        {
            history.Insert(0, new ChatMessageContent(AuthorRole.System, prompts[index]));
        }

        // The hint of the calling channel (for example "answer in chat style, no file paths") comes
        // last so it can narrow the rules above without overriding them.
        if (!string.IsNullOrWhiteSpace(systemHint))
        {
            history.AddSystemMessage(systemHint.Trim());
        }

        // The task list is only worth a hint when the tool is really registered; otherwise the
        // model would be told about a function it cannot call.
        if (IsRegistered(BuiltInPlugins.TasksPluginName))
        {
            var taskHint = _localization?["Tasks.SystemHint"];

            if (!string.IsNullOrWhiteSpace(taskHint))
            {
                history.AddSystemMessage(taskHint.Trim());
            }
        }

        return history;
    }

    /// <summary>
    /// Tells whether a plugin is currently registered, compared case-insensitively because the
    /// names arrive from settings and from the built-in catalog.
    /// </summary>
    /// <param name="pluginName">Name of the plugin.</param>
    /// <returns><see langword="true"/> when the plugin is part of the current kernel.</returns>
    private bool IsRegistered(string pluginName) =>
        RegisteredPlugins.Any(name => string.Equals(name, pluginName, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Adds a user message, including the pictures that came with it.
    /// </summary>
    /// <remarks>
    /// A picture reaches the model only when two conditions hold: the model reads images at all, and
    /// the file is still on disk. Otherwise the picture is described in words, so the model knows
    /// that something was sent without being handed content it cannot interpret - a silent drop
    /// would make the answer look wrong to the user.
    /// <para>
    /// When the host can recognize text in pictures, that text is used twice: it replaces the plain
    /// placeholder for a model without vision, and it is appended to the picture for a vision model
    /// if the user asked for it in the settings (<see cref="AppSettings.OcrImagesAlways"/>). The
    /// second case covers the small print a vision model tends to skip.
    /// </para>
    /// </remarks>
    /// <param name="history">Conversation to append to.</param>
    /// <param name="message">Message to add.</param>
    /// <param name="answerModel">Identifier of the model that answers this request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    private async Task AddUserMessageAsync(
        ChatHistory history,
        ChatMessageModel message,
        string? answerModel,
        CancellationToken cancellationToken)
    {
        var images = message.Attachments?.Where(static attachment =>
            attachment.Kind == ChatAttachmentKind.Image).ToList();

        if (images is null or { Count: 0 })
        {
            history.AddUserMessage(ComposeUserText(message));
            return;
        }

        var supportsVision = SupportsVision(answerModel);
        var alwaysOcr = _settings.Current.OcrImagesAlways;
        var items = new ChatMessageContentItemCollection { new TextContent(ComposeUserText(message)) };

        foreach (var image in images)
        {
            var data = TryReadImage(image);

            if (supportsVision && data is not null)
            {
                items.Add(new ImageContent(data, image.MimeType));
            }

            // A code is decoded for every model: a vision model sees the pixels of a QR code but
            // does not read its modules, so the payload is the answer - not a shortcut.
            var codes = await TryReadQrCodesAsync(image, data, cancellationToken).ConfigureAwait(false);

            if (codes is not null)
            {
                items.Add(new TextContent(DescribeQrCodes(image, codes)));
            }

            if (supportsVision && !alwaysOcr)
            {
                continue;
            }

            var text = await TryOcrAsync(image, data, cancellationToken).ConfigureAwait(false);

            if (supportsVision)
            {
                // The picture already travelled along; the text only adds what the model might miss.
                if (text is not null)
                {
                    items.Add(new TextContent(DescribeImageText(image, text)));
                }

                continue;
            }

            items.Add(new TextContent(text is null
                ? DescribeImage(image)
                : DescribeImageText(image, text)));
        }

        history.Add(new ChatMessageContent(AuthorRole.User, items));
    }

    /// <summary>
    /// Gets the text the model reads for one user message: the typed text followed by the content of
    /// the text files that were sent along.
    /// </summary>
    /// <param name="message">Message to compose.</param>
    /// <returns>The text that goes into the chat history.</returns>
    private static string ComposeUserText(ChatMessageModel message)
    {
        if (string.IsNullOrEmpty(message.AttachedText))
        {
            return message.Content;
        }

        return string.IsNullOrWhiteSpace(message.Content)
            ? message.AttachedText
            : message.Content + Environment.NewLine + Environment.NewLine + message.AttachedText;
    }

    /// <summary>Reads the text of a picture with the OCR engine of the host, when there is one.</summary>
    /// <param name="attachment">Stored picture.</param>
    /// <param name="data">Already read bytes, or <see langword="null"/> to read them here.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recognized text, or <see langword="null"/> when there is none.</returns>
    private async Task<string?> TryOcrAsync(
        ChatAttachment attachment,
        byte[]? data,
        CancellationToken cancellationToken)
    {
        if (_ocr is null || !_ocr.IsSupported)
        {
            return null;
        }

        data ??= TryReadImage(attachment);

        if (data is null or { Length: 0 })
        {
            return null;
        }

        try
        {
            var text = await _ocr.RecognizeAsync(data, cancellationToken).ConfigureAwait(false);

            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogDebug(ex, "Die Texterkennung für {File} ist fehlgeschlagen.", attachment.FileName);
            return null;
        }
    }

    /// <summary>Reads the bytes of a stored picture; a missing file is not an error.</summary>
    /// <param name="attachment">Stored picture.</param>
    /// <returns>The content, or <see langword="null"/> when it cannot be read.</returns>
    private byte[]? TryReadImage(ChatAttachment attachment)
    {
        if (_attachments is null || !_attachments.Exists(attachment))
        {
            return null;
        }

        try
        {
            return File.ReadAllBytes(_attachments.GetFullPath(attachment));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger?.LogDebug(ex, "Das Bild {File} konnte nicht gelesen werden.", attachment.FileName);
            return null;
        }
    }

    private string DescribeImage(ChatAttachment attachment)
        => _localization?.Get("Chat.Attachment.ImageNotSupported", attachment.FileName)
           ?? $"[{attachment.FileName}]";

    /// <summary>Decodes the QR codes of a picture with the decoder of the host, when there is one.</summary>
    /// <param name="attachment">Stored picture.</param>
    /// <param name="data">Already read bytes, or <see langword="null"/> to read them here.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The decoded content, or <see langword="null"/> when there is none.</returns>
    private async Task<string?> TryReadQrCodesAsync(
        ChatAttachment attachment,
        byte[]? data,
        CancellationToken cancellationToken)
    {
        if (_barcode is null || !_barcode.IsSupported)
        {
            return null;
        }

        data ??= TryReadImage(attachment);

        if (data is null or { Length: 0 })
        {
            return null;
        }

        try
        {
            var payloads = await _barcode.ReadAsync(data, cancellationToken).ConfigureAwait(false);

            return _barcodeFormatter.Format(payloads);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogDebug(ex, "Die QR-Codes in {File} konnten nicht gelesen werden.", attachment.FileName);
            return null;
        }
    }

    /// <summary>Labels decoded content so the model can tell it apart from the user's own words.</summary>
    /// <param name="attachment">Picture the codes were found on.</param>
    /// <param name="text">The decoded content.</param>
    /// <returns>The labelled text block.</returns>
    private string DescribeQrCodes(ChatAttachment attachment, string text)
        => _localization?.Get("Chat.Attachment.QrCode", attachment.FileName, text)
           ?? $"[{attachment.FileName} - QR code]{Environment.NewLine}{text}";

    /// <summary>Wraps recognized text so the model can tell it apart from the user's own words.</summary>
    /// <param name="attachment">Picture the text belongs to.</param>
    /// <param name="text">Recognized text.</param>
    /// <returns>The labelled text block.</returns>
    private string DescribeImageText(ChatAttachment attachment, string text)
        => _localization?.Get("Chat.Attachment.ImageText", attachment.FileName, text)
           ?? $"[{attachment.FileName} - recognized text]{Environment.NewLine}{text}";

    /// <summary>Tells whether a model reads pictures according to the local model database.</summary>
    /// <param name="modelId">Identifier of the answering model, or <see langword="null"/> for the profile one.</param>
    /// <returns><see langword="true"/> when the model supports vision.</returns>
    private bool SupportsVision(string? modelId)
    {
        if (_metadata is null)
        {
            return false;
        }

        var model = string.IsNullOrWhiteSpace(modelId) ? _providers.ActiveProfile.Model : modelId;
        return _metadata.Find(model)?.EffectiveCapabilities.SupportsVision == true;
    }

    /// <summary>
    /// Executes a tool call that the model wrote into its answer text and feeds the result back, so
    /// the next request can produce a real answer instead of showing JSON to the user.
    /// </summary>
    /// <remarks>
    /// The function is invoked through the kernel, so the approval filter and the image capture of
    /// the running request apply exactly as they do for a native tool call.
    /// </remarks>
    /// <param name="kernel">Kernel with the plugins of this request.</param>
    /// <param name="chat">Conversation that receives the result.</param>
    /// <param name="call">The call found in the answer text.</param>
    /// <param name="cancellationToken">Cancels the invocation.</param>
    /// <returns>
    /// <see langword="true"/> when a matching function ran and the conversation may continue;
    /// <see langword="false"/> when the text is not a usable call and must be shown as the answer.
    /// </returns>
    private async Task<bool> TryRunTextualToolCallAsync(
        Kernel kernel,
        ChatHistory chat,
        TextualToolCall call,
        CancellationToken cancellationToken)
    {
        var function = ResolveFunction(kernel, call.Name);

        if (function is null)
        {
            _logger?.LogDebug(
                "The text answer looks like a tool call for '{Function}', but no such function is registered; the text stays the answer.",
                call.Name);

            return false;
        }

        string resultText;

        try
        {
            _logger?.LogInformation(
                "The model wrote the tool call '{Plugin}.{Function}' as text; it is executed for this request instead of being shown.",
                function.PluginName,
                function.Name);

            var result = await function
                .InvokeAsync(kernel, CreateArguments(function, call.ArgumentsJson), cancellationToken)
                .ConfigureAwait(false);

            resultText = DescribeFunctionResult(result.GetValue<object>());
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The textual tool call '{Function}' failed.", call.Name);
            resultText = exception.Message;
        }

        chat.Add(new ChatMessageContent(
            AuthorRole.User,
            _localization?.Get("Chat.ToolCall.Result", function.Name, resultText)
            ?? $"The tool '{function.Name}' returned: {resultText}"));

        return true;
    }

    /// <summary>
    /// Finds the registered function a model named in a text call. Providers join plugin and
    /// function name with <c>_</c>, <c>.</c> or <c>-</c> (or not at all), so every form is tried.
    /// </summary>
    /// <param name="kernel">Kernel to search.</param>
    /// <param name="name">Name as written by the model.</param>
    /// <returns>The function, or <see langword="null"/> when nothing matches.</returns>
    private static KernelFunction? ResolveFunction(Kernel kernel, string name)
    {
        var candidate = name.Trim();
        if (candidate.Length == 0)
        {
            return null;
        }

        foreach (var plugin in kernel.Plugins)
        {
            if (plugin.TryGetFunction(candidate, out var direct))
            {
                return direct;
            }
        }

        foreach (var plugin in kernel.Plugins)
        {
            foreach (var separator in (ReadOnlySpan<char>)['_', '.', '-'])
            {
                var prefix = plugin.Name + separator;

                if (candidate.Length > prefix.Length
                    && candidate.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                    && plugin.TryGetFunction(candidate[prefix.Length..], out var prefixed))
                {
                    return prefixed;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Turns the JSON arguments of a text call into kernel arguments. Only parameters the function
    /// declares are taken over, so an invented field cannot break the invocation.
    /// </summary>
    /// <param name="function">Function that is about to run.</param>
    /// <param name="argumentsJson">Arguments as written by the model.</param>
    /// <returns>The arguments for the call, possibly empty.</returns>
    private KernelArguments CreateArguments(KernelFunction function, string argumentsJson)
    {
        var arguments = new KernelArguments();

        if (string.IsNullOrWhiteSpace(argumentsJson))
        {
            return arguments;
        }

        try
        {
            using var document = JsonDocument.Parse(argumentsJson);

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return arguments;
            }

            foreach (var property in document.RootElement.EnumerateObject())
            {
                var parameter = function.Metadata.Parameters
                    .FirstOrDefault(p => string.Equals(p.Name, property.Name, StringComparison.OrdinalIgnoreCase));

                if (parameter?.Name is not { Length: > 0 } parameterName
                    || ToArgumentValue(property.Value) is not { } value)
                {
                    continue;
                }

                arguments[parameterName] = value;
            }
        }
        catch (JsonException exception)
        {
            _logger?.LogDebug(exception, "The arguments of a textual tool call are not valid JSON.");
        }

        return arguments;
    }

    private static object? ToArgumentValue(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Number when element.TryGetInt32(out var number) => number,
        JsonValueKind.Number when element.TryGetInt64(out var wide) => wide,
        JsonValueKind.Number => element.GetDouble(),
        JsonValueKind.Object or JsonValueKind.Array => element.GetRawText(),
        _ => null,
    };

    /// <summary>
    /// Renders what a tool returned as text for the model. A picture is described, because the
    /// model either cannot read it or already received it through the image sink.
    /// </summary>
    /// <param name="value">Value of the function result.</param>
    /// <returns>Text for the follow-up request.</returns>
    private string DescribeFunctionResult(object? value) => value switch
    {
        null => string.Empty,
        ImageContent image => _localization?.Get("Chat.ToolCall.ImageDelivered", image.MimeType ?? string.Empty)
                              ?? "The tool sent an image to the user.",
        TextContent text => text.Text ?? string.Empty,
        KernelContent content => content.ToString() ?? string.Empty,
        _ => value.ToString() ?? string.Empty,
    };

    /// <summary>
    /// Resolves the identifier of the model that answers a request: an agent may name its own, and
    /// an empty name keeps the globally configured model.
    /// </summary>
    /// <param name="agent">Agent of the request, or <see langword="null"/> for a plain chat.</param>
    /// <returns>The model identifier, possibly <see langword="null"/> when nothing is configured.</returns>
    private string? ResolveAnswerModel(AgentConfig? agent)
        => string.IsNullOrWhiteSpace(agent?.Model) ? _providers.ActiveProfile.Model : agent!.Model.Trim();

    /// <summary>
    /// Stores what the provider reported for one request, so a later cost report can answer from
    /// stored numbers.
    /// </summary>
    /// <param name="agent">Agent of the request, or <see langword="null"/> for a plain chat.</param>
    /// <param name="approvalContext">Approval context of the request, which carries the session id.</param>
    /// <param name="usage">Reported usage, or <see langword="null"/> when the provider sent none.</param>
    /// <remarks>
    /// A provider that reports nothing simply leaves no entry: an entry with zero tokens would show
    /// up as a free request in the report. Bookkeeping never fails the answer the user is waiting
    /// for, so a broken log is downgraded to a warning.
    /// </remarks>
    private void RecordUsage(AgentConfig? agent, ToolApprovalContext? approvalContext, ChatTokenUsage? usage)
    {
        if (_usageLog is null || usage is null || usage.TotalTokens <= 0)
        {
            return;
        }

        try
        {
            var profile = _providers.ActiveProfile;

            _usageLog.Record(new UsageLogEntry(
                DateTimeOffset.Now,
                approvalContext?.SessionId,
                agent?.Name,
                ResolveAnswerModel(agent),
                profile.DisplayNameOrKind,
                profile.Descriptor.IsLocal,
                usage.PromptTokens,
                usage.CompletionTokens));
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "The usage of the request could not be logged.");
        }
    }
}
