using System;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Placeholder for areas implemented in later phases. Derives from <see cref="ViewModelBase"/>
/// so the view locator resolves it like any other page view model.
/// </summary>
public sealed class PlaceholderViewModel : ViewModelBase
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
