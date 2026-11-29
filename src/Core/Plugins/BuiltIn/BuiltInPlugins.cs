using System;
using System.Collections.Generic;
using System.Net.Http;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Creates the bundled Semantic Kernel plugins and returns them together with their registration names.
/// </summary>
public static class BuiltInPlugins
{
    public const string TimePluginName = "Time";
    public const string FilePluginName = "FileIO";
    public const string GrepPluginName = GrepPlugin.PluginName;
    public const string HttpPluginName = "Http";
    public const string SystemInfoPluginName = "SystemInfo";
    public const string WebScraperPluginName = "WebScraper";
    public const string UtcpBridgePluginName = UtcpBridgePlugin.PluginName;
    public const string CostReportPluginName = CostReportPlugin.PluginName;
    public const string NotifyPluginName = NotifyPlugin.PluginName;
    public const string SchedulingPluginName = SchedulingPlugin.PluginName;
    public const string ClipboardPluginName = ClipboardPlugin.PluginName;
    public const string GitPluginName = GitPlugin.PluginName;
    public const string ProcessesPluginName = ProcessesPlugin.PluginName;
    public const string ProgramControlPluginName = ProgramControlPlugin.PluginName;
    public const string InstalledProgramsPluginName = InstalledProgramsPlugin.PluginName;
    public const string NotesPluginName = NotesPlugin.PluginName;
    public const string WindowPluginName = WindowContextPlugin.PluginName;
    public const string TasksPluginName = TasksPlugin.PluginName;
    public const string OcrPluginName = OcrPlugin.PluginName;
    public const string QrCodePluginName = QrCodePlugin.PluginName;
    public const string ArchivePluginName = ArchivePlugin.PluginName;
    public const string EnvironmentPluginName = EnvironmentPlugin.PluginName;
    public const string AgentConfigPluginName = AgentConfigPlugin.PluginName;
    public const string SubAgentPluginName = SubAgentPlugin.PluginName;
        public const string KnowledgePluginName = KnowledgePlugin.PluginName;

    /// <summary>
    /// Gets the names of all bundled plugins. Used to tell built-in references in an agent card
    /// apart from plugins the importing machine has to provide itself.
    /// </summary>
    public static IReadOnlyList<string> KnownNames { get; } =
    [
        TimePluginName,
        FilePluginName,
        GrepPluginName,
        HttpPluginName,
        SystemInfoPluginName,
        WebScraperPluginName,
        NotifyPluginName,
        SchedulingPluginName,
        ClipboardPluginName,
        GitPluginName,
        ProcessesPluginName,
        ProgramControlPluginName,
        InstalledProgramsPluginName,
        NotesPluginName,
        WindowPluginName,
        TasksPluginName,
        ArchivePluginName,
        EnvironmentPluginName,
        OcrPluginName,
        QrCodePluginName,
        CostReportPluginName,
        AgentConfigPluginName,
        SubAgentPluginName,
                KnowledgePluginName,
        UtcpBridgePluginName,
    ];

    /// <summary>
    /// Builds all default plugins. The file plugin operates exclusively inside
    /// <c>{data directory}/workspace</c>. The UTCP bridge is appended last because it
    /// exposes every plugin created above over JSON-RPC. The notify plugin is only added when a
    /// decision service and a localization source are supplied, and the scheduling plugin only when
    /// the host has a trigger service, so hosts without UI keep working. The clipboard, window,
    /// process and git plugins are added when the host supplies their dependencies, because a
    /// headless host has neither a clipboard nor a desktop nor a repository. The program control
    /// plugin is always registered and reports a localized hint when no launcher or input service
    /// was supplied. The cost report plugin follows the same rule: without a usage log it answers
    /// with a localized hint instead of failing.
    /// </summary>
    public static IReadOnlyList<(string Name, object Plugin)> Create(
        IAppSettingsService settings,
        HttpClient? httpClient = null,
        IUserDecisionService? decisions = null,
        ILocalizationService? localization = null,
        ITriggerService? triggers = null,
        IScheduleExpressionParser? scheduleParser = null,
        IClipboardReader? clipboardReader = null,
        IClipboardWriter? clipboardWriter = null,
        IUiThreadDispatcher? uiDispatcher = null,
        IProcessSnapshotProvider? processes = null,
        IInstalledProgramProvider? installedPrograms = null,
        IWindowEnumerator? windows = null,
        IScreenCaptureService? screenCapture = null,
        IOcrService? ocr = null,
        Func<bool>? supportsVision = null,
        IBarcodeService? barcode = null,
        IProgramLauncher? programLauncher = null,
        IWindowInputService? windowInput = null,
        IUsageLog? usageLog = null,
        IModelMetadataSource? metadata = null,
        IAgentConfigStore? agentStore = null,
        IAgentSelfConfigContext? agentConfigContext = null,
        IAgentSelfConfigDialogService? agentConfigDialog = null,
        IAgentConfigChangeLog? agentConfigChangeLog = null,
        AgentConfigFieldCatalog? agentConfigFields = null,
        ISubagentService? subagentService = null,
                IAgentSelfConfigContext? subagentContext = null,
                IRagService? rag = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var workspace = ResolveWorkspaceDirectory(settings);

        var plugins = new List<(string Name, object Plugin)>
        {
            (TimePluginName, new TimePlugin()),
            (FilePluginName, new FileIOPlugin(workspace, localization)),
            (GrepPluginName, new GrepPlugin(workspace, localization)),
            (HttpPluginName, new HttpPlugin(httpClient)),
            (SystemInfoPluginName, new SystemInfoPlugin()),
            (WebScraperPluginName, new WebScraperPlugin(httpClient)),
            (ClipboardPluginName, new ClipboardPlugin(
                clipboardReader,
                clipboardWriter,
                localization,
                uiDispatcher)),
            (ProcessesPluginName, new ProcessesPlugin(processes, localization)),
            (ProgramControlPluginName, new ProgramControlPlugin(
                programLauncher,
                windowInput,
                windows,
                localization)),
            (InstalledProgramsPluginName, new InstalledProgramsPlugin(installedPrograms, localization)),
            (GitPluginName, new GitPlugin(workspace, localization)),
            (NotesPluginName, new NotesPlugin(
                ResolveNotesPath(settings),
                localization)),
            (WindowPluginName, new WindowContextPlugin(
                windows,
                screenCapture,
                supportsVision,
                localization)),
            (TasksPluginName, new TasksPlugin(localization)),
            (ArchivePluginName, new ArchivePlugin(workspace, localization)),
            (EnvironmentPluginName, new EnvironmentPlugin(localization)),
            (OcrPluginName, new OcrPlugin(
                workspace,
                ocr,
                screenCapture,
                windows,
                localization)),
            (QrCodePluginName, new QrCodePlugin(
                workspace,
                barcode,
                localization,
                ResolveAttachmentDirectory(settings))),
            (CostReportPluginName, new CostReportPlugin(
                usageLog,
                metadata,
                workspace,
                localization)),
        };

        if (decisions is not null && localization is not null)
        {
            plugins.Add((NotifyPluginName, new NotifyPlugin(decisions, localization)));
        }

        if (triggers is not null && localization is not null)
        {
            plugins.Add((SchedulingPluginName, new SchedulingPlugin(
                triggers,
                scheduleParser ?? new ScheduleExpressionParser(),
                localization)));
        }

        if (agentStore is not null
            && agentConfigContext is not null
            && agentConfigDialog is not null
            && agentConfigChangeLog is not null
            && agentConfigFields is not null
            && localization is not null)
        {
            plugins.Add((AgentConfigPluginName, new AgentConfigPlugin(
                agentStore,
                agentConfigContext,
                agentConfigDialog,
                agentConfigChangeLog,
                localization,
                agentConfigFields,
                () => [.. KnownNames])));
        }

        if (subagentService is not null
            && subagentContext is not null
            && localization is not null)
        {
            plugins.Add((SubAgentPluginName, new SubAgentPlugin(
                subagentService,
                subagentContext)));
        }

                plugins.Add((KnowledgePluginName, new KnowledgePlugin(rag, localization)));

        plugins.Add((UtcpBridgePluginName, UtcpBridgePlugin.FromPlugins(plugins)));

        return plugins;
    }

    /// <summary>Working directory of the file plugin (<c>{data directory}/workspace</c>).</summary>
    public static string ResolveWorkspaceDirectory(IAppSettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return System.IO.Path.Combine(
            AppSettingsPaths.ResolveDataDirectory(settings.Current),
            "workspace");
    }

    /// <summary>
    /// Folder the chat stores sent pictures in (<c>{data directory}/attachments</c>). The QR tool
    /// searches it as well, because a picture the user just sent does not live in the workspace.
    /// </summary>
    public static string ResolveAttachmentDirectory(IAppSettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return System.IO.Path.Combine(
            AppSettingsPaths.ResolveDataDirectory(settings.Current),
            "attachments");
    }

    /// <summary>Path of the note store (<c>{data directory}/notes.json</c>).</summary>
    public static string ResolveNotesPath(IAppSettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        return System.IO.Path.Combine(
            AppSettingsPaths.ResolveDataDirectory(settings.Current),
            "notes.json");
    }
}
