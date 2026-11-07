using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Localization;

/// <summary>
/// Zugriffspunkt für XAML-Markup-Extensions, die keinen DI-Konstruktor haben.
/// Wird beim App-Start gesetzt; im Design-Modus bleibt der Wert <c>null</c>.
/// </summary>
public static class LocalizationLocator
{
    public static ILocalizationService? Current { get; set; }
}
