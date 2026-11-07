using AvaloniaAgentWorkspace.Core.Settings;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Loads and persists user-specific settings (language, theme, provider profiles, data directory).
/// </summary>
public interface IAppSettingsService
{
    AppSettings Current { get; }

    string SettingsPath { get; }

    /// <summary>Reads the settings file (a missing or corrupt file falls back to defaults).</summary>
    void Load();

    /// <summary>Writes the current configuration back to disk.</summary>
    void Save();
}
