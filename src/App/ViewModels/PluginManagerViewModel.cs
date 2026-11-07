using System;
using System.Collections.ObjectModel;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Shows the plugins that the Semantic Kernel service has registered. Registration happens at
/// startup, so this page is read-only until runtime toggling is available.
/// </summary>
public sealed partial class PluginManagerViewModel : ViewModelBase
{
    private readonly ISemanticKernelService _kernel;
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    /// <summary>Initializes a new instance of the <see cref="PluginManagerViewModel"/> class.</summary>
    /// <param name="kernel">Semantic Kernel service providing the registered plugins.</param>
    /// <param name="localization">Localization service.</param>
    public PluginManagerViewModel(ISemanticKernelService kernel, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(localization);

        _kernel = kernel;
        _localization = localization;
        _cultureHandler = OnCultureChanged;
        _localization.CultureChanged += _cultureHandler;

        Plugins.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasPlugins));
        Reload();
    }

    /// <summary>Gets the registered plugins.</summary>
    public ObservableCollection<PluginItemViewModel> Plugins { get; } = [];

    /// <summary>Gets a value indicating whether any plugin is registered.</summary>
    public bool HasPlugins => Plugins.Count > 0;

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["PluginManager.Title"];

    /// <summary>Gets the localized page description.</summary>
    public string Description => _localization["PluginManager.Description"];

    /// <summary>Gets the localized hint about startup registration.</summary>
    public string ActivationHint => _localization["PluginManager.ActivationHint"];

    /// <summary>Gets the localized label of the refresh button.</summary>
    public string RefreshLabel => _localization["PluginManager.Refresh"];

    /// <summary>Gets the localized empty-state text.</summary>
    public string EmptyState => _localization["PluginManager.Empty"];

    /// <summary>Gets the localized plugin count.</summary>
    public string CountText => _localization.Get("PluginManager.Count", Plugins.Count);

    /// <summary>Rebuilds the list from the kernel service.</summary>
    [RelayCommand]
    private void Refresh() => Reload();

    private void Reload()
    {
        var names = _kernel.RegisteredPlugins
            .OrderBy(static name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Plugins.Clear();

        foreach (var name in names)
        {
            Plugins.Add(new PluginItemViewModel(_localization, name));
        }

        OnPropertyChanged(nameof(CountText));
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs args)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(ActivationHint));
        OnPropertyChanged(nameof(RefreshLabel));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(CountText));

        foreach (var plugin in Plugins)
        {
            plugin.RefreshLocalizedText();
        }
    }
}
