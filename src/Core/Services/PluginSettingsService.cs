using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default <see cref="IPluginSettingsService"/>: keeps the per-plugin configuration values in the
/// settings file so they survive a restart.
/// </summary>
/// <remarks>
/// A package declares no settings schema, so the values are stored verbatim. The service only
/// validates the identifiers — it never interprets a key or a value, which keeps the host working
/// with plugins it has never seen. Everything is written to the settings file in plain text.
/// </remarks>
public sealed class PluginSettingsService : IPluginSettingsService
{
    private readonly IAppSettingsService _settingsService;
    private readonly Lock _sync = new();

    /// <summary>Initializes a new instance of the <see cref="PluginSettingsService"/> class.</summary>
    /// <param name="settingsService">Settings service that owns the persisted values.</param>
    public PluginSettingsService(IAppSettingsService settingsService)
    {
        ArgumentNullException.ThrowIfNull(settingsService);

        _settingsService = settingsService;
    }

    /// <inheritdoc />
    public event EventHandler? SettingsChanged;

    /// <inheritdoc />
    public IReadOnlyDictionary<string, string> GetSettings(string packageId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        var key = Normalize(packageId);

        lock (_sync)
        {
            if (!_settingsService.Current.PluginSettings.TryGetValue(key, out var values) ||
                values is null)
            {
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            // A copy keeps the caller from mutating the persisted state by accident, and the
            // comparer turns the stored list into a case-insensitive lookup.
            return new Dictionary<string, string>(values, StringComparer.OrdinalIgnoreCase);
        }
    }

    /// <inheritdoc />
    public void Set(string packageId, string key, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        var packageKey = Normalize(packageId);
        var trimmedKey = key.Trim();
        var changed = false;

        lock (_sync)
        {
            var settings = _settingsService.Current;

            if (!settings.PluginSettings.TryGetValue(packageKey, out var values) || values is null)
            {
                values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                settings.PluginSettings[packageKey] = values;
            }

            // A key that differs only in casing is the same setting: update it in place instead of
            // storing a second entry the user can no longer tell apart.
            var existingKey = values.Keys.FirstOrDefault(candidate =>
                string.Equals(candidate, trimmedKey, StringComparison.OrdinalIgnoreCase));

            if (existingKey is null)
            {
                values[trimmedKey] = value;
                changed = true;
            }
            else if (!string.Equals(values[existingKey], value, StringComparison.Ordinal))
            {
                values[existingKey] = value;
                changed = true;
            }

            if (changed)
            {
                _settingsService.Save();
            }
        }

        if (changed)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public bool Remove(string packageId, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var packageKey = Normalize(packageId);
        var trimmedKey = key.Trim();
        bool removed;

        lock (_sync)
        {
            var settings = _settingsService.Current;

            if (!settings.PluginSettings.TryGetValue(packageKey, out var values) || values is null)
            {
                return false;
            }

            var existingKey = values.Keys.FirstOrDefault(candidate =>
                string.Equals(candidate, trimmedKey, StringComparison.OrdinalIgnoreCase));

            removed = existingKey is not null && values.Remove(existingKey);

            // An empty list is indistinguishable from "never configured", so the package entry is
            // dropped as well and the settings file stays free of empty shells.
            if (values.Count == 0)
            {
                settings.PluginSettings.Remove(packageKey);
                removed = true;
            }

            if (removed)
            {
                _settingsService.Save();
            }
        }

        if (removed)
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        return removed;
    }

    /// <summary>
    /// Normalises a package id to the key used in the settings file. Lower-casing keeps two casing
    /// variants of the same NuGet id from holding two different configurations.
    /// </summary>
    private static string Normalize(string packageId) => packageId.Trim().ToLowerInvariant();
}
