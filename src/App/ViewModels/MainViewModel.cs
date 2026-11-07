using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Ui;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Shell view model: exposes the pages behind the navigation targets.
/// Selection and presentation are handled by the PleasantUI <c>NavigationView</c>.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private readonly IPluginUiRegistry _pluginUiRegistry;

    public MainViewModel(
        ILocalizationService localization,
        ChatViewModel chat,
        AgentEditorViewModel agentEditor,
        PromptBuilderViewModel promptBuilder,
        PluginManagerViewModel pluginManager,
        SettingsViewModel settings,
        IPluginUiRegistry pluginUiRegistry)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(agentEditor);
        ArgumentNullException.ThrowIfNull(promptBuilder);
        ArgumentNullException.ThrowIfNull(pluginManager);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(pluginUiRegistry);

        ChatPage = chat;
        AgentEditorPage = agentEditor;
        PromptBuilderPage = promptBuilder;
        MarketplacePage = new PlaceholderViewModel(localization, "Marketplace.Title");
        PluginManagerPage = pluginManager;
        SettingsPage = settings;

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
    public PlaceholderViewModel MarketplacePage { get; }

    /// <summary>Page of the plugin management.</summary>
    public PluginManagerViewModel PluginManagerPage { get; }

    /// <summary>Page of the settings.</summary>
    public SettingsViewModel SettingsPage { get; }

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
