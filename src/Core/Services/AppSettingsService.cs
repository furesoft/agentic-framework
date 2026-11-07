using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Settings;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Loads and saves <see cref="AppSettings"/> as JSON at
/// <c>%APPDATA%\AvaloniaAgentWorkspace\appsettings.user.json</c>.
/// </summary>
public sealed class AppSettingsService : IAppSettingsService
{
    public const string AppFolderName = "AvaloniaAgentWorkspace";
    public const string SettingsFileName = "appsettings.user.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public AppSettingsService(string? settingsPath = null)
    {
        SettingsPath = settingsPath ?? Path.Combine(DefaultDataDirectory, SettingsFileName);
        Current = new AppSettings();
    }

    public AppSettings Current { get; private set; }

    public string SettingsPath { get; }

    /// <summary>Default data directory (<c>%APPDATA%\AvaloniaAgentWorkspace</c>).</summary>
    public static string DefaultDataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        AppFolderName);

    public void Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                Current = new AppSettings();
                return;
            }

            var json = File.ReadAllText(SettingsPath);
            Current = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A corrupt or locked file must not prevent startup.
            Current = new AppSettings();
        }
    }

    public void Save()
    {
        var directory = Path.GetDirectoryName(SettingsPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(Current, SerializerOptions));
    }
}
