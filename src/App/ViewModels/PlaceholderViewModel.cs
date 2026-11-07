using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Placeholder for areas implemented in later phases.
/// </summary>
public sealed class PlaceholderViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;

    public PlaceholderViewModel(ILocalizationService localization, string titleKey)
    {
        ArgumentNullException.ThrowIfNull(localization);

        _localization = localization;
        TitleKey = titleKey;

        // The localization service stores culture handlers as weak references, so the
        // delegate needs a strong root here to stay subscribed.
        _cultureHandler = (_, _) => OnCultureChanged();
        _localization.CultureChanged += _cultureHandler;
    }

    public string TitleKey { get; }

    /// <summary>Localized page title.</summary>
    public string Title => _localization[TitleKey];

    /// <summary>Explanation that the area is not implemented yet.</summary>
    public string Body => _localization["Placeholder.Body"];

    private void OnCultureChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Body));
    }
}
