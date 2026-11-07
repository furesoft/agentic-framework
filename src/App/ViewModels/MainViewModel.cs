using System.Collections.ObjectModel;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using Icons = PleasantUI.MaterialIcons;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Shell-ViewModel: hält die Navigationsziele und die aktuell sichtbare Seite.
/// </summary>
public sealed partial class MainViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;

    public MainViewModel(
        ILocalizationService localization,
        SettingsViewModel settings)
    {
        _localization = localization;

        Items =
        [
            new NavigationItem(localization, "Nav.Chat", Icons.ChatOutline, new PlaceholderViewModel(localization, "Chat.Title")),
            new NavigationItem(localization, "Nav.AgentEditor", Icons.RobotOutline, new PlaceholderViewModel(localization, "AgentEditor.Title")),
            new NavigationItem(localization, "Nav.PromptBuilder", Icons.TextBoxEditOutline, new PlaceholderViewModel(localization, "PromptBuilder.Title")),
            new NavigationItem(localization, "Nav.Marketplace", Icons.StorefrontOutline, new PlaceholderViewModel(localization, "Marketplace.Title")),
            new NavigationItem(localization, "Nav.PluginManager", Icons.PuzzleOutline, new PlaceholderViewModel(localization, "PluginManager.Title")),
            new NavigationItem(localization, "Nav.Settings", Icons.CogOutline, settings),
        ];

        _selectedItem = Items[0];
    }

    public ObservableCollection<NavigationItem> Items { get; }

    [ObservableProperty]
    private NavigationItem? _selectedItem;

    public string Header => _localization["Nav.Header"];
}
