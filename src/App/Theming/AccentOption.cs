using System.Collections.Generic;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.Theming;

/// <summary>
/// A selectable accent color. An empty <see cref="Hex"/> means "use the system accent color".
/// </summary>
public sealed class AccentOption : ObservableObject
{
    private string _name = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="AccentOption"/> class.</summary>
    /// <param name="localizationKey">Localization key of the display name.</param>
    /// <param name="hex">Accent color in <c>#AARRGGBB</c> notation; <see langword="null"/> for the system accent.</param>
    public AccentOption(string localizationKey, string? hex)
    {
        LocalizationKey = localizationKey;
        Hex = hex ?? string.Empty;
        Brush = new ImmutableSolidColorBrush(
            IsSystemAccent ? ThemeApplier.GetSystemAccentColor() : Color.Parse(Hex));
    }

    /// <summary>Gets the localization key of the display name.</summary>
    public string LocalizationKey { get; }

    /// <summary>Gets the persisted accent color in <c>#AARRGGBB</c> notation.</summary>
    public string Hex { get; }

    /// <summary>Gets a value indicating whether the system accent color is used.</summary>
    public bool IsSystemAccent => Hex.Length == 0;

    /// <summary>Gets the brush used to preview the accent color.</summary>
    public IBrush Brush { get; }

    /// <summary>Gets or sets the localized display name.</summary>
    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }
}

/// <summary>Built-in accent colors offered in the settings.</summary>
internal static class AccentPalette
{
    /// <summary>Creates the palette.</summary>
    public static IReadOnlyList<AccentOption> Create() =>
    [
        new("Settings.AccentSystem", null),
        new("Settings.AccentBlue", "#FF0078D4"),
        new("Settings.AccentTeal", "#FF00A0A0"),
        new("Settings.AccentGreen", "#FF0F7B0F"),
        new("Settings.AccentPurple", "#FF744DA9"),
        new("Settings.AccentPink", "#FFC239B3"),
        new("Settings.AccentOrange", "#FFCA5010"),
        new("Settings.AccentRed", "#FFC42B1C"),
    ];
}
