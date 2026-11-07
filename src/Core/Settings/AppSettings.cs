namespace AvaloniaAgentWorkspace.Core.Settings;

/// <summary>
/// Benutzerspezifische Einstellungen (persistiert in <c>appsettings.user.json</c>).
/// </summary>
public sealed class AppSettings
{
    /// <summary>Sprachcode (<c>de</c>/<c>en</c>); leer = Systemsprache verwenden.</summary>
    public string Language { get; set; } = string.Empty;

    /// <summary><c>System</c>, <c>Light</c> oder <c>Dark</c>.</summary>
    public string Theme { get; set; } = "System";

    public string LlmEndpoint { get; set; } = "http://localhost:1234/v1";

    /// <summary>LM Studio ignoriert den Modellnamen meist, Semantic Kernel verlangt aber einen.</summary>
    public string LlmModel { get; set; } = "local-model";

    public string LlmApiKey { get; set; } = "lm-studio";

    public double Temperature { get; set; } = 0.7;

    /// <summary>Optionales Datenverzeichnis; leer = Standard unter <c>%APPDATA%</c>.</summary>
    public string? DataDirectory { get; set; }
}
