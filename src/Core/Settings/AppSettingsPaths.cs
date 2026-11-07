using System;
using AvaloniaAgentWorkspace.Core.Services;

namespace AvaloniaAgentWorkspace.Core.Settings;

/// <summary>
/// Resolves the folders that are derived from <see cref="AppSettings"/>. Keeping the rules in one
/// place makes the settings page and the stores agree on the same directory.
/// </summary>
public static class AppSettingsPaths
{
    /// <summary>
    /// Returns the configured data directory, or the default under <c>%APPDATA%</c> when no value is
    /// set. A relative path is resolved against the current working directory so a manually edited
    /// settings file stays usable.
    /// </summary>
    /// <param name="settings">The settings to read the directory from.</param>
    public static string ResolveDataDirectory(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var configured = settings.DataDirectory;

        if (string.IsNullOrWhiteSpace(configured))
        {
            return AppSettingsService.DefaultDataDirectory;
        }

        var trimmed = configured.Trim();

        return System.IO.Path.GetFullPath(trimmed);
    }
}
