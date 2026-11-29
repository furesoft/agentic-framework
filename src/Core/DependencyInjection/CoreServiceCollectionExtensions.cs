using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Localization;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Plugins.Composition;
using AvaloniaAgentWorkspace.Core.Plugins.Marketplace;
using AvaloniaAgentWorkspace.Core.Plugins.Ui;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using AvaloniaAgentWorkspace.Core.Agents;
using AvaloniaAgentWorkspace.Core.Rag;
using AvaloniaAgentWorkspace.Core.Workflows;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.DependencyInjection;

/// <summary>
/// Registers all core services (settings, localization, Semantic Kernel).
/// </summary>
public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddCoreServices(
        this IServiceCollection services,
        Action<LocalizationOptions>? configureLocalization = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var localizationOptions = new LocalizationOptions();
        configureLocalization?.Invoke(localizationOptions);
        services.AddSingleton(localizationOptions);

        services.AddSingleton<IAppSettingsService>(_ =>
        {
            var service = new AppSettingsService();
            service.Load();
            return service;
        });

        services.AddSingleton<ILocalizationService>(sp =>
        {
            var settings = sp.GetRequiredService<IAppSettingsService>().Current;
            var service = new LocalizationService(localizationOptions);
            var startupCulture = LocalizationService.ResolveStartupCulture(
                settings.Language,
                service.AvailableCultures);

            service.SetCulture(startupCulture);
            return service;
        });

        services.AddSingleton<IAgentConfigStore>(sp =>
            new JsonAgentConfigStore(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetService<ILogger<JsonAgentConfigStore>>()));

        services.AddSingleton<AgentConfigFieldCatalog>();
        services.AddSingleton<IAgentSelfConfigContext, AgentSelfConfigContext>();
        services.AddSingleton<IAgentConfigChangeLog, AgentConfigChangeLog>();
        services.TryAddSingleton<IAgentSelfConfigDialogService, NullAgentSelfConfigDialogService>();

        // The subagent plugin is created inside the kernel factory, so the service must not hold the
// kernel itself: the resolver breaks the cycle (a direct dependency hangs the container silently).
        services.AddSingleton<ISubagentService>(sp => new SubagentService(
            sp.GetRequiredService<IAgentConfigStore>(),
            () => sp.GetRequiredService<ISemanticKernelService>(),
            sp.GetRequiredService<ILocalizationService>()));

        services.AddSingleton<IChatSessionStore>(sp =>
            new JsonChatSessionStore(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetService<ILogger<JsonChatSessionStore>>()));

        services.AddSingleton<IAgentCardService>(sp =>
            new AgentCardService(sp.GetService<ILogger<AgentCardService>>()));

        // No-op on platforms without a login entry; the app host replaces it with the real one.
        services.TryAddSingleton<IAutostartService, NullAutostartService>();

        // Single source of truth for endpoint, model, key and headers of every request.
        services.AddSingleton<IModelProviderCatalog>(sp =>
            new ModelProviderCatalog(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetService<ILogger<ModelProviderCatalog>>()));

        // Remembers the approvals of a session and decides together with the mode of the running
        // request whether a tool call has to stop and ask. The per-session grants are in memory
        // only; permanent grants live in the settings file so "always allow" survives a restart.
        services.AddSingleton<IToolApprovalService>(sp =>
            new ToolApprovalService(sp.GetService<IAppSettingsService>()));

        // Replaced by the app host with the dialog; the no-op answers "deny" so an unexpected
        // question never runs a tool the user did not see.
        services.TryAddSingleton<IToolApprovalPrompt, NullToolApprovalPrompt>();

        // Registered once and attached to every kernel the service builds, so a provider switch
        // does not lose the interceptor.
        services.AddSingleton<ToolApprovalFunctionFilter>(sp =>
            new ToolApprovalFunctionFilter(
                sp.GetRequiredService<IToolApprovalService>(),
                sp.GetRequiredService<IToolApprovalPrompt>(),
                sp.GetService<ILogger<ToolApprovalFunctionFilter>>()));

        // Notifications: the host implementation is UI-bound and gets replaced by the app layer;
        // without one every request simply reports "no decision", which keeps agents running.
        services.TryAddSingleton<IHostNotificationService, NullHostNotificationService>();

        // Remembers what was shown, so a later notification centre can list it. Persisted next to
        // the settings file.
        services.AddSingleton<INotificationHistoryService>(sp =>
            new NotificationHistoryService(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetService<ILogger<NotificationHistoryService>>()));

        // One serialized queue for questions, so two automations cannot fight over the user's
        // attention at the same time.
        services.AddSingleton<IUserDecisionService>(sp =>
            new UserDecisionService(
                sp.GetRequiredService<IHostNotificationService>(),
                sp.GetRequiredService<INotificationHistoryService>(),
                sp.GetRequiredService<ILocalizationService>(),
                sp.GetService<ILogger<UserDecisionService>>()));

        // Offers the decisions that were left open when the application last ended.
        services.AddSingleton<IOpenDecisionService>(sp =>
            new OpenDecisionService(
                sp.GetRequiredService<INotificationHistoryService>(),
                sp.GetRequiredService<IHostNotificationService>(),
                sp.GetService<ILogger<OpenDecisionService>>()));

        // The run log of the automation feature; in memory only, it answers "what happened
        // recently" and is not meant as an audit trail across restarts.
        services.AddSingleton<ITriggerRunLog>(static _ => new TriggerRunLog());

        // Reports outside the window. The core ships the no-op; a channel module replaces it, which
        // keeps the trigger feature free of transport knowledge.
        services.TryAddSingleton<ITriggerDelivery, NullTriggerDelivery>();

        // Text recognition in pictures. The core cannot ship an engine (the OCR of the operating
        // system needs a platform-specific target framework), so the host replaces this no-op with
        // a real implementation. TryAdd keeps an already registered one intact.
        services.TryAddSingleton<IOcrService>(NullOcrService.Instance);

        // Decoding QR codes. Same reason as the text recognition: the decoder is a package the core
        // does not carry, so the host replaces this no-op with the real one after the core ran.
        services.TryAddSingleton<IBarcodeService>(NullBarcodeService.Instance);

        // Executes one trigger through the normal chat path, including the permission check.
        // The kernel resolves the trigger service (its scheduling plugin), so the runner must not
        // resolve the kernel eagerly - that would be a dependency cycle.
        services.AddSingleton<ITriggerRunner>(sp =>
            new TriggerRunner(
                () => sp.GetRequiredService<ISemanticKernelService>(),
                sp.GetRequiredService<IAgentConfigStore>(),
                sp.GetRequiredService<IUserDecisionService>(),
                sp.GetRequiredService<ILocalizationService>(),
                sp.GetRequiredService<ITriggerRunLog>(),
                sp.GetRequiredService<ITriggerDelivery>(),
                sp.GetService<ILogger<TriggerRunner>>()));

        // Watches schedule, interval, file and webhook triggers and starts the runs.
        services.AddSingleton<ITriggerScheduler>(sp =>
            new TriggerScheduler(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<ITriggerRunner>(),
                sp.GetRequiredService<ITriggerRunLog>(),
                sp.GetService<ILogger<TriggerScheduler>>()));

        // Read/write facade for the management page: saves and reloads the scheduler in one go.
        services.AddSingleton<ITriggerService>(sp =>
            new TriggerService(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<ITriggerScheduler>()));

        // Turns natural language or a builder choice into the cron expression that is persisted.
        services.AddSingleton<IScheduleExpressionParser, ScheduleExpressionParser>();

        // Every request adds its reported tokens here, so the cost report plugin answers from
        // stored numbers instead of recalculating a history it does not have.
        services.TryAddSingleton<IUsageLog>(sp => new JsonUsageLog(
            sp.GetRequiredService<IAppSettingsService>(),
            logger: sp.GetService<ILogger<JsonUsageLog>>()));

        // Developer tool data: the raw payloads of every tool call, kept in memory only.
        services.TryAddSingleton<IToolCallLog>(static _ => new ToolCallLog());

                // The local knowledge base. Embeddings come from the active provider profile, so a local
                // LM Studio or Ollama installation is enough; without a configured embedding model the
                // service reports itself as unavailable instead of failing.
                services.AddSingleton<IEmbeddingService>(sp =>
                {
                    var providers = sp.GetService<IModelProviderCatalog>();
                    var settingsService = sp.GetService<IAppSettingsService>();

                    return providers is not null && settingsService is not null
                        ? new ProviderEmbeddingService(providers, settingsService)
                        : NullEmbeddingService.Instance;
                });

                services.AddSingleton<RagIndexStore>(sp =>
                {
                    var settingsService = sp.GetRequiredService<IAppSettingsService>();
                    return new RagIndexStore(
                        () => AppSettingsPaths.ResolveDataDirectory(settingsService.Current),
                        sp.GetService<ILogger<RagIndexStore>>());
                });

                services.AddSingleton<IRagService>(sp => new RagService(
                    sp.GetRequiredService<IEmbeddingService>(),
                    sp.GetRequiredService<RagIndexStore>(),
                    sp.GetService<ILogger<RagService>>()));

                        // Workflows are stored next to the agents and run through the same kernel, so a step obeys
                        // exactly the tool approvals and permissions of its agent.
                        services.AddSingleton<IWorkflowStore>(sp => new JsonWorkflowStore(
                    sp.GetRequiredService<IAppSettingsService>(),
                    sp.GetService<ILogger<JsonWorkflowStore>>()));

                        services.AddSingleton<IWorkflowService>(sp => new WorkflowService(
                    sp.GetRequiredService<IAgentConfigStore>(),
                    sp.GetRequiredService<ISemanticKernelService>(),
                    sp.GetRequiredService<ILocalizationService>()));

        services.AddSingleton<ISemanticKernelService>(sp =>
        {
            var settingsService = sp.GetRequiredService<IAppSettingsService>();
            var kernelService = new SemanticKernelService(
                settingsService,
                sp.GetRequiredService<IModelProviderCatalog>(),
                sp.GetService<ILogger<SemanticKernelService>>(),
                sp.GetRequiredService<ToolApprovalFunctionFilter>(),
                sp.GetRequiredService<IModelMetadataSource>(),
                sp.GetRequiredService<IChatAttachmentStore>(),
                sp.GetService<ILocalizationService>(),
                sp.GetService<IOcrService>(),
                sp.GetService<IBarcodeService>(),
                sp.GetService<IUsageLog>(),
                sp.GetService<IToolCallLog>(),
                sp.GetService<IAgentSelfConfigContext>());

            foreach (var (name, plugin) in BuiltInPlugins.Create(
                settingsService,
                httpClient: null,
                decisions: sp.GetService<IUserDecisionService>(),
                localization: sp.GetService<ILocalizationService>(),
                triggers: sp.GetService<ITriggerService>(),
                scheduleParser: sp.GetService<IScheduleExpressionParser>(),
                clipboardReader: sp.GetService<IClipboardReader>(),
                clipboardWriter: sp.GetService<IClipboardWriter>(),
                uiDispatcher: sp.GetService<IUiThreadDispatcher>(),
                processes: sp.GetService<IProcessSnapshotProvider>(),
                installedPrograms: sp.GetService<IInstalledProgramProvider>(),
                windows: sp.GetService<IWindowEnumerator>(),
                screenCapture: sp.GetService<IScreenCaptureService>(),
                ocr: sp.GetService<IOcrService>(),
                barcode: sp.GetService<IBarcodeService>(),
                programLauncher: sp.GetService<IProgramLauncher>(),
                windowInput: sp.GetService<IWindowInputService>(),
                usageLog: sp.GetService<IUsageLog>(),
                metadata: sp.GetService<IModelMetadataSource>(),
                agentStore: sp.GetService<IAgentConfigStore>(),
                agentConfigContext: sp.GetService<IAgentSelfConfigContext>(),
                agentConfigDialog: sp.GetService<IAgentSelfConfigDialogService>(),
                agentConfigChangeLog: sp.GetService<IAgentConfigChangeLog>(),
                agentConfigFields: sp.GetService<AgentConfigFieldCatalog>(),
                subagentService: sp.GetService<ISubagentService>(),
                subagentContext: sp.GetService<IAgentSelfConfigContext>(),
                rag: sp.GetService<IRagService>(),
                supportsVision: () =>
                {
                    var metadata = sp.GetService<IModelMetadataSource>();
                    var catalog = sp.GetService<IModelProviderCatalog>();

                    return metadata is not null
                        && catalog is not null
                        && metadata.Find(catalog.ActiveProfile.Model)
                            ?.EffectiveCapabilities.SupportsVision == true;
                }))
            {
                kernelService.RegisterPlugin(plugin, name);
            }

            // Modules that live in their own project (the Telegram channel, for example) register a
            // plugin source in the container; the kernel factory only enumerates them, so the core
            // never references a module directly.
            foreach (var source in sp.GetServices<IKernelPluginSource>())
            {
                try
                {
                    kernelService.RegisterPlugin(source.CreatePlugin(), source.Name);
                }
                catch (Exception ex)
                {
                    sp.GetService<ILogger<SemanticKernelService>>()?.LogWarning(
                        ex,
                        "The kernel plugin source {Source} could not be registered.",
                        source.Name);
                }
            }

            return kernelService;
        });

        // Asks the active provider whether it answers at all. The chat page disables itself when
        // the answer is no.
        services.AddSingleton<ILlmConnectionProbe>(sp =>
            new LlmConnectionProbe(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<IModelProviderCatalog>(),
                httpClient: null,
                sp.GetService<ILogger<LlmConnectionProbe>>()));

        services.AddSingleton<ILlmAvailabilityService>(sp =>
            new LlmAvailabilityService(
                sp.GetRequiredService<ILlmConnectionProbe>(),
                sp.GetService<ILogger<LlmAvailabilityService>>()));

        // Keeps a local copy of the public model database (models.dev), refreshed at most once a
        // day. It supplies capabilities, token limits and reference prices for models whose own
        // provider reports none, and works offline from the cached file.
        services.AddSingleton<IModelMetadataSource>(sp =>
            new ModelsDevCatalogService(
                sp.GetRequiredService<IAppSettingsService>(),
                httpClient: null,
                sp.GetService<ILogger<ModelsDevCatalogService>>()));

        // Suggests the models the active provider reports, so the settings page does not have to
        // rely on the user typing an id. A failure leaves the list empty instead of blocking.
        services.AddSingleton<IModelCatalogService>(sp =>
            new ModelCatalogService(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<IModelProviderCatalog>(),
                httpClient: null,
                sp.GetService<ILogger<ModelCatalogService>>(),
                catalogTimeout: null,
                metadata: sp.GetRequiredService<IModelMetadataSource>()));

        // Finds providers that run on this machine, so the settings page can offer a running
        // LM Studio or Ollama instead of expecting its address to be typed from memory.
        services.AddSingleton<ILocalProviderDiscoveryService>(sp =>
            new LocalProviderDiscoveryService(
                sp.GetRequiredService<IModelCatalogService>(),
                sp.GetService<ILogger<LocalProviderDiscoveryService>>()));

        services.AddTransient<IMCPServerAdapter>(sp =>
            new LocalMcpAdapter(sp.GetService<ILoggerFactory>()));

        // Adapters are single-use, so the server service asks for a fresh one per connection.
        services.AddSingleton<Func<IMCPServerAdapter>>(sp =>
            () => new LocalMcpAdapter(sp.GetService<ILoggerFactory>()));

        // Keeps the configured MCP servers connected and their tools registered with the kernel.
        services.AddSingleton<IMcpServerService>(sp =>
            new McpServerService(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<ISemanticKernelService>(),
                sp.GetRequiredService<Func<IMCPServerAdapter>>(),
                sp.GetService<ILogger<McpServerService>>()));


        // The app layer replaces these with implementations that reach the real clipboard. TryAdd
        // keeps that override regardless of the registration order.
        services.TryAddSingleton<IClipboardReader, NullClipboardReader>();
        services.TryAddSingleton<IClipboardWriter, NullClipboardWriter>();

        // Access to the clipboard has to happen on the UI thread; the core stays free of the UI
        // framework by only knowing this abstraction, and headless hosts run the action inline.
        services.TryAddSingleton<IUiThreadDispatcher, ImmediateUiThreadDispatcher>();

        // Process list and window/screen access are host capabilities as well: the app layer
        // replaces them with implementations that reach the operating system.
        services.TryAddSingleton<IProcessSnapshotProvider, SystemProcessSnapshotProvider>();

        // The installed-program list is a host capability as well; it reads the Windows uninstall
        // registry keys and stays empty on platforms without such a catalog.
        if (OperatingSystem.IsWindows())
        {
            services.TryAddSingleton<IInstalledProgramProvider, SystemInstalledProgramProvider>();
        }
        else
        {
            services.TryAddSingleton<IInstalledProgramProvider, NullInstalledProgramProvider>();
        }

        // Same override contract: the app layer swaps in a picker backed by the window's storage
        // provider, while headless hosts keep the no-op implementation.
        services.TryAddSingleton<IFilePickerService, NullFilePickerService>();

        // The app layer replaces this with the packaging based installer. TryAdd keeps the
        // no-op fallback for hosts that are not installed, and the service above stays the only
        // entry point the UI uses either way.
        services.TryAddSingleton<IUpdateInstaller>(_ => new NullUpdateInstaller());

        services.AddSingleton<IUpdateService>(sp =>
            new UpdateService(
                sp.GetRequiredService<IUpdateInstaller>(),
                sp.GetService<ILogger<UpdateService>>()));

        // Collects the navigation pages of the loaded UI plugins. The shell subscribes to it and
        // adds or removes entries while the application runs.
        services.AddSingleton<IPluginUiRegistry, PluginUiRegistry>();

        // Owns the capabilities the user approved per plugin package. Persisted in the settings
        // file, so the consent decision survives a restart.
        services.AddSingleton<IPluginPermissionService>(sp =>
            new PluginPermissionService(sp.GetRequiredService<IAppSettingsService>()));

        // The permission dialog needs UI types, so the core offers a no-op that reports "cancelled".
        // The app layer replaces it; TryAdd keeps that override regardless of order.
        services.TryAddSingleton<IPluginPermissionDialogService, NullPluginPermissionDialogService>();

        // Owns the configuration values the user set per plugin package. Plugins declare no
        // settings schema, so the list is kept opaque and only persisted.
        services.AddSingleton<IPluginSettingsService>(sp =>
            new PluginSettingsService(sp.GetRequiredService<IAppSettingsService>()));

        // The default loader searches the public NuGet feed. Hosts without network access can
        // still swap in NullNuGetPluginLoader; TryAdd keeps that override regardless of order.
        services.TryAddSingleton<INuGetPluginLoader>(sp =>
            new DynamicPluginLoader(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<IPluginPackageManager>(),
                sp.GetRequiredService<IPluginCompositionService>(),
                sp.GetRequiredService<IPluginPermissionService>(),
                sp.GetRequiredService<ISemanticKernelService>(),
                sp.GetRequiredService<IPluginUiRegistry>(),
                sp.GetRequiredService<ILogger<DynamicPluginLoader>>()));

        // Owns the on-disk plugin packages; every plugin stage installs through this service so
        // the {plugins}/{id}/{version} layout stays in one place.
        services.AddSingleton<IPluginPackageManager>(sp =>
            new PluginPackageManager(
                sp.GetRequiredService<IAppSettingsService>(),
                sp.GetRequiredService<ILogger<PluginPackageManager>>()));

        // Loads installed packages into a collectible load context and composes their MEF exports;
        // the logger stays optional so composition works in hosts without logging.
        services.AddSingleton<IPluginCompositionService>(sp =>
            new PluginCompositionService(sp.GetService<ILogger<PluginCompositionService>>()));

        services.AddSingleton<IPromptVariableResolver>(sp =>
            new PromptVariableResolver(
                sp.GetRequiredService<ISemanticKernelService>(),
                sp.GetRequiredService<IClipboardReader>(),
                null,
                sp.GetService<ILogger<PromptVariableResolver>>()));

        // Files that travel with a chat message. The bytes live in the data directory; the session
        // only keeps the reference, so a session file stays readable and portable.
        services.AddSingleton<IChatAttachmentStore>(sp =>
        {
            var settings = sp.GetRequiredService<IAppSettingsService>();
            return new ChatAttachmentStore(() => AppSettingsPaths.ResolveDataDirectory(settings.Current));
        });

        // Compacting a conversation replaces the history with a model-written summary. It needs
        // nothing but the kernel, so every host gets it; a host without a kernel gets the core one.
        services.AddSingleton<IChatCompactionService>(sp =>
            new ChatCompactionService(sp.GetRequiredService<ISemanticKernelService>()));

        // Secrets of the mobile channel. Hosts without a platform key store fall back to the
        // identity protector, which keeps the token readable instead of pretending it is encrypted.
        services.TryAddSingleton<ISecretProtector, NullSecretProtector>();

        // Speech: the bridge needs transcription and a renderer for voice answers. Both are
        // optional - without a transcription endpoint a voice message is answered with a hint, and
        // without a renderer the answer stays text.
        services.TryAddSingleton<ISpeechAudioFileService, NullSpeechAudioFileService>();

        // Reading answers out loud is a device capability, not a bridge one: the core ships a no-op
        // and the desktop host swaps in the speech engine of the operating system.
        services.TryAddSingleton<ISpeechSynthesisService>(NullSpeechSynthesisService.Instance);

        services.TryAddSingleton<ISpeechRecognitionService>(sp =>
        {
            var settings = sp.GetRequiredService<IAppSettingsService>();
            var protector = sp.GetRequiredService<ISecretProtector>();

            return new OpenAiSpeechRecognitionService(
                () =>
                {
                    var channel = settings.Current.Telegram;

                    return (
                        channel.TranscriptionEndpoint,
                        channel.TranscriptionModel,
                        channel.ResolveTranscriptionApiKey(protector));
                },
                httpClient: null,
                sp.GetService<ILogger<OpenAiSpeechRecognitionService>>());
        });

        // Approval routing: the modal prompt is the host's job, so the core only knows the
        // abstraction. Without a host implementation every question is denied.
        services.TryAddSingleton<IModalToolApprovalPrompt, NullToolApprovalPrompt>();

        services.AddSingleton<IToolApprovalPrompt>(sp =>
            new ToolApprovalPromptRouter(
                sp.GetRequiredService<IModalToolApprovalPrompt>(),
                sp.GetService<ILogger<ToolApprovalPromptRouter>>()));

        return services;
    }
}
