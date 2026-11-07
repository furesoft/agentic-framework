using System.Collections.ObjectModel;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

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
            new NavigationItem(localization, "Nav.Chat", "\uE8BD", new PlaceholderViewModel(localization, "Chat.Title")),
            new NavigationItem(localization, "Nav.AgentEditor", "\uE77B", new PlaceholderViewModel(localization, "AgentEditor.Title")),
            new NavigationItem(localization, "Nav.PromptBuilder", "\uE70F", new PlaceholderViewModel(localization, "PromptBuilder.Title")),
            new NavigationItem(localization, "Nav.Marketplace", "\uE719", new PlaceholderViewModel(localization, "Marketplace.Title")),
            new NavigationItem(localization, "Nav.PluginManager", "\uE74C", new PlaceholderViewModel(localization, "PluginManager.Title")),
            new NavigationItem(localization, "Nav.Settings", "\uE713", settings),
        ];

        _selectedItem = Items[0];
    }

    public ObservableCollection<NavigationItem> Items { get; }

    [ObservableProperty]
    private NavigationItem? _selectedItem;

    public string Header => _localization["Nav.Header"];
}
