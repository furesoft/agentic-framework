using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One row of the slash command list above the input. It holds the technical name of the command and
/// the localized texts, so the view only binds and never decides which commands exist.
/// </summary>
public sealed class ChatCommandSuggestionViewModel
{
    /// <summary>Initializes a new instance of the <see cref="ChatCommandSuggestionViewModel"/> class.</summary>
    /// <param name="descriptor">The command this row offers.</param>
    /// <param name="localization">Localization service for the description and usage line.</param>
    /// <exception cref="ArgumentNullException">A parameter is <see langword="null"/>.</exception>
    public ChatCommandSuggestionViewModel(ChatCommandDescriptor descriptor, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        ArgumentNullException.ThrowIfNull(localization);

        Descriptor = descriptor;
        CommandName = "/" + descriptor.Name;
        Description = localization[descriptor.DescriptionKey];
        Usage = localization[descriptor.UsageKey];
    }

    /// <summary>Gets the command this row stands for.</summary>
    public ChatCommandDescriptor Descriptor { get; }

    /// <summary>Gets the command as it has to be typed, including the leading slash.</summary>
    public string CommandName { get; }

    /// <summary>Gets the localized one-line description of the command.</summary>
    public string Description { get; }

    /// <summary>Gets the localized usage line, for example <c>/model [name]</c>.</summary>
    public string Usage { get; }
}
