namespace AvaloniaAgentWorkspace.Core.Localization;

/// <summary>
/// Konfiguration der Lokalisierung.
/// </summary>
public sealed class LocalizationOptions
{
    /// <summary>Kultur, die verwendet wird, wenn keine gespeicherte und keine Systemkultur passt.</summary>
    public string DefaultCulture { get; set; } = "en";

    /// <summary>Kultur, deren Texte als Fallback für fehlende Schlüssel dienen.</summary>
    public string FallbackCulture { get; set; } = "en";

    /// <summary>
    /// Optionales Verzeichnis mit zusätzlichen/überschreibenden <c>{culture}.json</c>-Dateien
    /// (z. B. für Nutzer-Übersetzungen ohne neuen Build).
    /// </summary>
    public string? OverrideDirectory { get; set; }
}
