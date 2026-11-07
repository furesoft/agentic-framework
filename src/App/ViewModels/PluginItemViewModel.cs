using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Read-only list entry for one registered plugin. The description is resolved from the
/// localization catalog, so a language switch only needs a notification instead of a rebuild.
/// </summary>
public sealed class PluginItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;

    /// <summary>Initializes a new instance of the <see cref="PluginItemViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="name">Registration name of the plugin.</param>
    public PluginItemViewModel(ILocalizationService localization, string name)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        _localization = localization;
        Name = name;
    }

    /// <summary>Gets the registration name of the plugin.</summary>
    public string Name { get; }

    /// <summary>Gets the localized description of the plugin.</summary>
    public string Description
    {
        get
        {
            var key = "Plugins." + Name + ".Description";
            var text = _localization[key];

            return string.IsNullOrWhiteSpace(text) || string.Equals(text, key, StringComparison.Ordinal)
                ? _localization["PluginManager.UnknownPlugin"]
                : text;
        }
    }

    /// <summary>Notifies the bound view that the description text changed.</summary>
    public void RefreshLocalizedText() => OnPropertyChanged(nameof(Description));
}
