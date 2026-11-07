using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One entry of the discovery dropdown: a local provider that answered, plus the localized line
/// that describes it. Like <see cref="ProviderOption"/> the text is resolved through the
/// localization service and refreshed on a language switch, so a list that is already on screen
/// follows the new language.
/// </summary>
public sealed class LocalProviderOption : ObservableObject
{
    private readonly ILocalizationService _localization;
    private string _summary;

    /// <summary>Initializes a new instance of the <see cref="LocalProviderOption"/> class.</summary>
    /// <param name="suggestion">Provider that answered during the discovery run.</param>
    /// <param name="localization">Localization service of the application.</param>
    public LocalProviderOption(LocalProviderSuggestion suggestion, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(suggestion);
        ArgumentNullException.ThrowIfNull(localization);

        Suggestion = suggestion;
        _localization = localization;
        _summary = BuildSummary();
    }

    /// <summary>Gets the discovered provider this entry stands for.</summary>
    public LocalProviderSuggestion Suggestion { get; }

    /// <summary>Gets the kind of provider, used to pick the matching profile.</summary>
    public ModelProviderKind Kind => Suggestion.Kind;

    /// <summary>Gets the localized line shown in the dropdown.</summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    /// <summary>Re-renders the line after the language changed.</summary>
    public void Refresh() => Summary = BuildSummary();

    private string BuildSummary()
    {
        var kindName = _localization[Suggestion.DisplayNameKey];

        // A kind without a catalog entry would otherwise show its raw key.
        if (string.Equals(kindName, Suggestion.DisplayNameKey, StringComparison.Ordinal))
        {
            kindName = Suggestion.Kind.ToString();
        }

        return _localization.Get(
            "Settings.Discovery.Item",
            kindName,
            Suggestion.Endpoint,
            Suggestion.ModelCount);
    }
}
