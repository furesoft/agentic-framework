using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Keeps the configuration values the user set for a plugin package and persists them in the
/// settings file.
/// </summary>
/// <remarks>
/// Plugins declare no settings schema, so the host stores an opaque key/value list per package.
/// Values are written in plain text into <c>appsettings.user.json</c>; secrets such as API keys are
/// deliberately not supported here — they belong to the encrypted profile storage (see phase MP).
/// Package ids and keys are compared case-insensitively, because NuGet ids are case-insensitive and
/// a second casing must not produce a second, unreviewed entry.
/// </remarks>
public interface IPluginSettingsService
{
    /// <summary>Raised after a value was added, changed or removed.</summary>
    event EventHandler? SettingsChanged;

    /// <summary>Gets the configuration values of a package.</summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <returns>A snapshot of the values; empty when nothing was configured.</returns>
    IReadOnlyDictionary<string, string> GetSettings(string packageId);

    /// <summary>Sets a configuration value and persists it, adding it when it is new.</summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <param name="key">Setting name; surrounding whitespace is ignored.</param>
    /// <param name="value">Value to store.</param>
    void Set(string packageId, string key, string value);

    /// <summary>Removes a configuration value and persists the decision.</summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <param name="key">Setting name.</param>
    /// <returns><see langword="true"/> when a value was removed, otherwise <see langword="false"/>.</returns>
    bool Remove(string packageId, string key);
}
