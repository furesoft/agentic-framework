using System;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// A selectable UI language. The display name comes from the language catalog, so it follows
/// the active UI language and can change at runtime.
/// </summary>
public sealed class CultureOption : ObservableObject
{
    private string _name = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="CultureOption"/> class.</summary>
    /// <param name="culture">Culture represented by this option.</param>
    public CultureOption(CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);

        Culture = culture;
        LocalizationKey = $"Language.{culture.Name}";
    }

    /// <summary>Gets the represented culture.</summary>
    public CultureInfo Culture { get; }

    /// <summary>Gets the localization key of the display name.</summary>
    public string LocalizationKey { get; }

    /// <summary>Gets or sets the localized display name.</summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// Resolves the display name from the catalog. Languages without a catalog entry fall back
    /// to the native culture name so the list never shows a raw key.
    /// </summary>
    /// <param name="localization">Localization service of the application.</param>
    public void RefreshName(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        var localized = localization[LocalizationKey];
        Name = string.Equals(localized, LocalizationKey, StringComparison.Ordinal)
            ? Culture.DisplayName
            : localized;
    }
}
