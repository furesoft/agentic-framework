using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Platzhalter für Bereiche, die in späteren Phasen umgesetzt werden.
/// </summary>
public sealed class PlaceholderViewModel : ViewModelBase
{
    private readonly ILocalizationService _localization;

    public PlaceholderViewModel(ILocalizationService localization, string titleKey)
    {
        _localization = localization;
        TitleKey = titleKey;
    }

    public string TitleKey { get; }

    public string Title => _localization[TitleKey];

    public string Body => _localization["Placeholder.Body"];
}

/// <summary>
/// Eintrag der linken Navigationsspalte.
/// </summary>
public sealed class NavigationItem : ObservableObject
{
    private readonly ILocalizationService _localization;

    public NavigationItem(ILocalizationService localization, string titleKey, string glyph, ViewModelBase content)
    {
        _localization = localization;
        TitleKey = titleKey;
        Glyph = glyph;
        Content = content;
        _localization.CultureChanged += (_, _) => OnPropertyChanged(nameof(Title));
    }

    public string TitleKey { get; }

    public string Glyph { get; }

    public ViewModelBase Content { get; }

    public string Title => _localization[TitleKey];
}
