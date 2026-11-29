using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Plugins.Ui;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Shell view model: exposes the pages behind the navigation targets.
/// Selection and presentation are handled by the PleasantUI <c>NavigationView</c>.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly IPluginUiRegistry _pluginUiRegistry;

    /// <param name="marketplace">Page of the plugin marketplace.</param>
    /// <param name="toolInspector">Developer page of the recorded tool calls.</param>
    /// <param name="costDashboard">Page with the token and cost statistics.</param>
    public MainViewModel(
        ChatViewModel chat,
        AgentEditorViewModel agentEditor,
        PromptBuilderViewModel promptBuilder,
        PluginMarketplaceViewModel marketplace,
        PluginManagerViewModel pluginManager,
        McpServersViewModel mcpServers,
        TriggersViewModel triggers,
        TelegramViewModel telegram,
        NotificationsViewModel notifications,
        SettingsViewModel settings,
        ToolApprovalsViewModel toolApprovals,
        ToolInspectorViewModel toolInspector,
        CostDashboardViewModel costDashboard,
                WorkflowsViewModel workflows,
        IPluginUiRegistry pluginUiRegistry)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(agentEditor);
        ArgumentNullException.ThrowIfNull(promptBuilder);
        ArgumentNullException.ThrowIfNull(marketplace);
        ArgumentNullException.ThrowIfNull(pluginManager);
        ArgumentNullException.ThrowIfNull(mcpServers);
        ArgumentNullException.ThrowIfNull(triggers);
        ArgumentNullException.ThrowIfNull(telegram);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(toolApprovals);
        ArgumentNullException.ThrowIfNull(toolInspector);
        ArgumentNullException.ThrowIfNull(costDashboard);
                ArgumentNullException.ThrowIfNull(workflows);
        ArgumentNullException.ThrowIfNull(pluginUiRegistry);

        ChatPage = chat;
        AgentEditorPage = agentEditor;
        PromptBuilderPage = promptBuilder;
        MarketplacePage = marketplace;
        PluginManagerPage = pluginManager;
        McpServersPage = mcpServers;
        TriggersPage = triggers;
        TelegramPage = telegram;
        NotificationsPage = notifications;
        SettingsPage = settings;
        ToolApprovalsPage = toolApprovals;
        ToolInspectorPage = toolInspector;
        CostDashboardPage = costDashboard;
        WorkflowsPage = workflows;

        _pluginUiRegistry = pluginUiRegistry;
        PluginPages = pluginUiRegistry.Pages;

        // A package load runs in the background, so the shell marshals to its own thread when it
        // builds the entries.
        _pluginUiRegistry.PagesChanged += OnPluginPagesChanged;
    }

    /// <summary>Raised after <see cref="PluginPages"/> changed.</summary>
    public event EventHandler? PluginPagesChanged;

    /// <summary>Page of the chat area.</summary>
    public ChatViewModel ChatPage { get; }

    /// <summary>Page of the agent management.</summary>
    public AgentEditorViewModel AgentEditorPage { get; }

    /// <summary>Page of the prompt builder.</summary>
    public PromptBuilderViewModel PromptBuilderPage { get; }

    /// <summary>Page of the marketplace.</summary>
    public PluginMarketplaceViewModel MarketplacePage { get; }

    /// <summary>Page of the plugin management.</summary>
    public PluginManagerViewModel PluginManagerPage { get; }

    /// <summary>Page of the MCP server management.</summary>
    public McpServersViewModel McpServersPage { get; }

    /// <summary>Page of the automation management.</summary>
    public TriggersViewModel TriggersPage { get; }

    /// <summary>Gets the settings page of the Telegram channel.</summary>
    public TelegramViewModel TelegramPage { get; }

    /// <summary>Page of the notification centre.</summary>
    public NotificationsViewModel NotificationsPage { get; }

    /// <summary>Page of the settings.</summary>
    public SettingsViewModel SettingsPage { get; }

    /// <summary>Page of the tool approval settings, a sub page of the settings.</summary>
    public ToolApprovalsViewModel ToolApprovalsPage { get; }

    /// <summary>Developer page that shows the raw payloads of the recorded tool calls.</summary>
    public ToolInspectorViewModel ToolInspectorPage { get; }

    /// <summary>Page that shows the token consumption and the estimated cost per period.</summary>
    public CostDashboardViewModel CostDashboardPage { get; }

        /// <summary>Page that manages agent pipelines.</summary>
        public WorkflowsViewModel WorkflowsPage { get; }

    /// <summary>
    /// Navigation pages the loaded plugins contribute. The window builds the navigation entries
    /// from this snapshot whenever <see cref="PluginPagesChanged"/> fires, so a freshly installed
    /// plugin shows up without a restart.
    /// </summary>
    public IReadOnlyList<PluginPage> PluginPages { get; private set; }

    private void OnPluginPagesChanged(object? sender, EventArgs e)
    {
        PluginPages = _pluginUiRegistry.Pages;
        OnPropertyChanged(nameof(PluginPages));
        PluginPagesChanged?.Invoke(this, EventArgs.Empty);
    }
}
