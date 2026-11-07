using System;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Shell view model: exposes the pages behind the navigation targets.
/// Selection and presentation are handled by the PleasantUI <c>NavigationView</c>.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    public MainViewModel(
        ILocalizationService localization,
        ChatViewModel chat,
        AgentEditorViewModel agentEditor,
        PromptBuilderViewModel promptBuilder,
        PluginManagerViewModel pluginManager,
        SettingsViewModel settings)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(agentEditor);
        ArgumentNullException.ThrowIfNull(promptBuilder);
        ArgumentNullException.ThrowIfNull(pluginManager);
        ArgumentNullException.ThrowIfNull(settings);

        ChatPage = chat;
        AgentEditorPage = agentEditor;
        PromptBuilderPage = promptBuilder;
        MarketplacePage = new PlaceholderViewModel(localization, "Marketplace.Title");
        PluginManagerPage = pluginManager;
        SettingsPage = settings;
    }

    /// <summary>Page of the chat area.</summary>
    public ChatViewModel ChatPage { get; }

    /// <summary>Page of the agent management.</summary>
    public AgentEditorViewModel AgentEditorPage { get; }

    /// <summary>Page of the prompt builder.</summary>
    public PromptBuilderViewModel PromptBuilderPage { get; }

    /// <summary>Page of the marketplace.</summary>
    public PlaceholderViewModel MarketplacePage { get; }

    /// <summary>Page of the plugin management.</summary>
    public PluginManagerViewModel PluginManagerPage { get; }

    /// <summary>Page of the settings.</summary>
    public SettingsViewModel SettingsPage { get; }
}
