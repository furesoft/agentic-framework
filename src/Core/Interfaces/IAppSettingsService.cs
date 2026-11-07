using AvaloniaAgentWorkspace.Core.Settings;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Lädt und speichert benutzerspezifische Einstellungen (Sprache, Theme, LLM-Endpunkt, Datenverzeichnis).
/// </summary>
public interface IAppSettingsService
{
    AppSettings Current { get; }

    string SettingsPath { get; }

    /// <summary>Liest die Datei (fehlende oder defekte Datei führt zu Defaults).</summary>
    void Load();

    /// <summary>Schreibt die aktuelle Konfiguration zurück auf die Platte.</summary>
    void Save();
}
