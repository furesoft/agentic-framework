using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One entry of the provider dropdown: a profile plus the name to show for it. The name is
/// resolved from the catalog through the profile's descriptor and refreshed on a language switch,
/// exactly like <see cref="CultureOption"/>: a list that captured its labels at construction would
/// keep the old language until the settings page is reopened.
/// </summary>
public sealed class ProviderOption : ObservableObject
{
    private readonly ModelProviderProfile _profile;
    private string _name;

    /// <summary>Initializes a new instance of the <see cref="ProviderOption"/> class.</summary>
    /// <param name="profile">Profile this entry stands for.</param>
    public ProviderOption(ModelProviderProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        _profile = profile;
        LocalizationKey = profile.Descriptor.DisplayNameKey;
        _name = profile.DisplayNameOrKind;
    }

    /// <summary>Gets the profile, so the page can read and write its endpoint, model and key.</summary>
    public ModelProviderProfile Profile => _profile;

    /// <summary>Gets the stable id used to activate the profile.</summary>
    public string Id => _profile.Id;

    /// <summary>Gets the localization key of the kind's display name.</summary>
    public string LocalizationKey { get; }

    /// <summary>Gets the display name shown in the dropdown.</summary>
    public string Name
    {
        get => _name;
        private set => SetProperty(ref _name, value);
    }

    /// <summary>
    /// Resolves the display name. A name the user gave the profile wins over the generic kind
    /// name; a kind without a catalog entry falls back to its enum name so no raw key is shown.
    /// </summary>
    /// <param name="localization">Localization service of the application.</param>
    public void RefreshName(ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(localization);

        if (!string.IsNullOrWhiteSpace(_profile.DisplayName))
        {
            Name = _profile.DisplayNameOrKind;
            return;
        }

        var localized = localization[LocalizationKey];
        Name = string.Equals(localized, LocalizationKey, StringComparison.Ordinal)
            ? _profile.DisplayNameOrKind
            : localized;
    }
}
