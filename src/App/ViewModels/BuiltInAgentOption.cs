using System;
using AvaloniaAgentWorkspace.Core.Agents;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One entry of the built-in agent picker. The text is resolved through the localization service
/// and refreshed on a language switch, so a list that is already on screen follows the new
/// language instead of showing the previous one.
/// </summary>
public sealed class BuiltInAgentOption : ObservableObject
{
    private readonly ILocalizationService _localization;
    private string _name;
    private string _description;

    /// <summary>Initializes a new instance of the <see cref="BuiltInAgentOption"/> class.</summary>
    /// <param name="definition">Built-in agent this entry stands for.</param>
    /// <param name="localization">Localization service of the application.</param>
    public BuiltInAgentOption(BuiltInAgentDefinition definition, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(localization);

        Definition = definition;
        _localization = localization;
        _name = localization[definition.NameKey];
        _description = localization[definition.DescriptionKey];
    }

    /// <summary>Gets the built-in agent this entry stands for.</summary>
    public BuiltInAgentDefinition Definition { get; }

    /// <summary>Gets the localized agent name.</summary>
    public string Name
    {
        get => _name;
        private set => SetProperty(ref _name, value);
    }

    /// <summary>Gets the localized one-line description.</summary>
    public string Description
    {
        get => _description;
        private set => SetProperty(ref _description, value);
    }

    /// <summary>Re-resolves the texts after the language changed.</summary>
    public void Refresh()
    {
        Name = _localization[Definition.NameKey];
        Description = _localization[Definition.DescriptionKey];
    }
}
