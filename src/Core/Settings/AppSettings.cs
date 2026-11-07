namespace AvaloniaAgentWorkspace.Core.Settings;

/// <summary>
/// User-specific settings (persisted in <c>appsettings.user.json</c>).
/// </summary>
public sealed class AppSettings
{    /// <summary>Language code (<c>de</c>/<c>en</c>); empty means use the system language.</summary>
    public string Language { get; set; } = string.Empty;

    /// <summary><c>System</c>, <c>Light</c> or <c>Dark</c>.</summary>
    public string Theme { get; set; } = "System";

    /// <summary>
    /// Accent color in <c>#AARRGGBB</c> notation; <see langword="null"/> means the system accent color.
    /// </summary>
    public string? AccentColor { get; set; }

    public string LlmEndpoint { get; set; } = "http://localhost:1234/v1";

    /// <summary>LM Studio mostly ignores the model name, but Semantic Kernel requires one.</summary>
    public string LlmModel { get; set; } = "local-model";

    public string LlmApiKey { get; set; } = "lm-studio";

    public double Temperature { get; set; } = 0.7;

    /// <summary>Optional data directory; empty means the default under <c>%APPDATA%</c>.</summary>
    public string? DataDirectory { get; set; }

    /// <summary>
    /// Approved host capabilities per plugin package id, in the notation produced by
    /// <c>PluginPermissions.Format</c> (for example <c>FileSystem, Network</c>). Keys are stored
    /// lower-cased, because NuGet package ids are case-insensitive.
    /// </summary>
    /// <remarks>
    /// Only the approval is persisted — the capabilities a package requires are re-read from the
    /// package itself on every activation, so a new package version cannot inherit an approval it
    /// never asked for.
    /// </remarks>
    public Dictionary<string, string> PluginPermissions { get; set; } = [];
}
