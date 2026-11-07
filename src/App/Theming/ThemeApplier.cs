using System;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using PleasantUI.Core;

namespace AvaloniaAgentWorkspace.App.Theming;

/// <summary>
/// Applies the persisted theme variant and accent color to the running application.
/// </summary>
/// <remarks>
/// <para>
/// The theme variant is controlled through <see cref="Application.RequestedThemeVariant"/>. PleasantUI's own
/// <c>PleasantSettings.Theme</c> only knows the literals <c>System</c>, <c>Custom</c> and <c>VGUI</c>, so the
/// explicit light/dark choice is owned by the application.
/// </para>
/// <para>
/// The accent color is controlled through <see cref="PleasantSettings"/>: assigning one of its properties
/// updates the resource dictionaries immediately and is persisted by PleasantUI itself.
/// </para>
/// </remarks>
internal static class ThemeApplier
{
    /// <summary>Accent used when the platform does not report a system accent color.</summary>
    private static readonly Color FallbackAccent = Color.Parse("#FF0078D4");

    /// <summary>Applies the theme variant and the accent color.</summary>
    /// <param name="theme"><c>System</c>, <c>Light</c> or <c>Dark</c>.</param>
    /// <param name="accentHex">Accent color in <c>#AARRGGBB</c> notation; empty means the system accent color.</param>
    public static void Apply(string? theme, string? accentHex)
    {
        ApplyTheme(theme);
        ApplyAccent(accentHex);
    }

    /// <summary>Applies the theme variant.</summary>
    /// <param name="theme"><c>System</c>, <c>Light</c> or <c>Dark</c>.</param>
    public static void ApplyTheme(string? theme)
    {
        if (Application.Current is not { } app)
        {
            return;
        }

        app.RequestedThemeVariant = theme switch
        {
            "Light" => ThemeVariant.Light,
            "Dark" => ThemeVariant.Dark,
            _ => ThemeVariant.Default,
        };
    }

    /// <summary>Applies the accent color.</summary>
    /// <param name="accentHex">Accent color in <c>#AARRGGBB</c> notation; empty means the system accent color.</param>
    public static void ApplyAccent(string? accentHex)
    {
        if (PleasantSettings.Current is not { } settings)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(accentHex))
        {
            // Follow the platform accent and refresh it immediately instead of waiting for the next color change.
            settings.PreferUserAccentColor = true;
            settings.NumericalAccentColor = ToUInt32(GetSystemAccentColor());
            return;
        }

        settings.PreferUserAccentColor = false;
        settings.NumericalAccentColor = ToUInt32(Color.Parse(accentHex));
    }

    /// <summary>Returns the accent color reported by the platform, or a neutral fallback.</summary>
    internal static Color GetSystemAccentColor()
    {
        var accent = Application.Current?.PlatformSettings?.GetColorValues().AccentColor1;
        return accent is { A: > 0 } color ? color : FallbackAccent;
    }

    /// <summary>Packs a color into the ARGB layout expected by <see cref="Color.FromUInt32"/>.</summary>
    private static uint ToUInt32(Color color) =>
        ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
}
