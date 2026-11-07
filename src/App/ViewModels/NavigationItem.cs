using System;
using Avalonia.Media;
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

    public NavigationItem(ILocalizationService localization, string titleKey, Geometry icon, ViewModelBase content)
    {
        ArgumentNullException.ThrowIfNull(icon);

        _localization = localization;
        TitleKey = titleKey;
        Icon = icon;
        Content = content;
        _localization.CultureChanged += (_, _) => OnPropertyChanged(nameof(Title));
    }

    public string TitleKey { get; }

    /// <summary>Icon des Navigationsziels als MaterialIcon-Geometrie.</summary>
    public Geometry Icon { get; }

    public ViewModelBase Content { get; }

    public string Title => _localization[TitleKey];
}
