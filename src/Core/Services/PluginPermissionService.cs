using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Plugins.Security;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default <see cref="IPluginPermissionService"/>: keeps the approved capabilities in the settings
/// file so an approval survives a restart.
/// </summary>
/// <remarks>
/// The service never reads a package's declaration; it only stores what the user approved. The
/// requirement is supplied by the caller (the loader, which composed the package), so a new
/// package version always has to be approved for the capabilities it actually declares.
/// </remarks>
public sealed class PluginPermissionService : IPluginPermissionService
{
    private readonly IAppSettingsService _settingsService;
    private readonly Lock _sync = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginPermissionService"/> class.
    /// </summary>
    /// <param name="settingsService">Settings service that owns the persisted approvals.</param>
    public PluginPermissionService(IAppSettingsService settingsService)
    {
        ArgumentNullException.ThrowIfNull(settingsService);

        _settingsService = settingsService;
    }

    /// <inheritdoc />
    public event EventHandler? PermissionsChanged;

    /// <inheritdoc />
    public PluginPermission GetGranted(string packageId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        var key = Normalize(packageId);

        if (_settingsService.Current.PluginPermissions.TryGetValue(key, out var value))
        {
            return PluginPermissions.Parse(value);
        }

        return PluginPermission.None;
    }

    /// <inheritdoc />
    public bool IsGranted(string packageId, PluginPermission required) =>
        PluginPermissions.Covers(GetGranted(packageId), required);

    /// <inheritdoc />
    public void Grant(string packageId, PluginPermission permissions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        var key = Normalize(packageId);
        var effective = GetGranted(packageId) | permissions;

        // Nothing approved is the same as no approval at all: keep the settings file free of
        // entries that grant nothing.
        if (effective == PluginPermission.None)
        {
            return;
        }

        var formatted = PluginPermissions.Format(effective);

        lock (_sync)
        {
            if (_settingsService.Current.PluginPermissions.TryGetValue(key, out var existing) &&
                string.Equals(existing, formatted, StringComparison.Ordinal))
            {
                return;
            }

            _settingsService.Current.PluginPermissions[key] = formatted;
            _settingsService.Save();
        }

        PermissionsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void SetGranted(string packageId, PluginPermission permissions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        var key = Normalize(packageId);
        bool changed;

        lock (_sync)
        {
            if (permissions == PluginPermission.None)
            {
                // Only the fixed capabilities are withdrawn here: the package's own capabilities
                // are a separate approval and are cleared by SetGrantedCustom or Revoke.
                changed = _settingsService.Current.PluginPermissions.Remove(key);
            }
            else
            {
                var formatted = PluginPermissions.Format(permissions);
                changed =
                    !_settingsService.Current.PluginPermissions.TryGetValue(key, out var existing) ||
                    !string.Equals(existing, formatted, StringComparison.Ordinal);

                if (changed)
                {
                    _settingsService.Current.PluginPermissions[key] = formatted;
                }
            }

            if (changed)
            {
                _settingsService.Save();
            }
        }

        if (changed)
        {
            PermissionsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<string> GetGrantedCustom(string packageId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        var key = Normalize(packageId);

        return _settingsService.Current.PluginCustomPermissions.TryGetValue(key, out var values)
            ? PluginCustomPermissions.NormalizeSet(values)
            : [];
    }

    /// <inheritdoc />
    public bool IsCustomGranted(string packageId, IEnumerable<string> required) =>
        PluginCustomPermissions.Covers(GetGrantedCustom(packageId), required);

    /// <inheritdoc />
    public void SetGrantedCustom(string packageId, IEnumerable<string> customIds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        var key = Normalize(packageId);
        var normalized = PluginCustomPermissions.NormalizeSet(customIds);
        bool changed;

        lock (_sync)
        {
            if (normalized.Count == 0)
            {
                changed = _settingsService.Current.PluginCustomPermissions.Remove(key);
            }
            else
            {
                changed = !_settingsService.Current.PluginCustomPermissions.TryGetValue(key, out var existing) ||
                          !AreEqual(existing, normalized);

                if (changed)
                {
                    _settingsService.Current.PluginCustomPermissions[key] = [.. normalized];
                }
            }

            if (changed)
            {
                _settingsService.Save();
            }
        }

        if (changed)
        {
            PermissionsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc />
    public bool HasAnyGrant(string packageId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        return GetGranted(packageId) != PluginPermission.None ||
               GetGrantedCustom(packageId).Count > 0;
    }

    /// <inheritdoc />
    public bool Revoke(string packageId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        var key = Normalize(packageId);
        bool removed;

        lock (_sync)
        {
            removed = _settingsService.Current.PluginPermissions.Remove(key);

            // A full withdrawal has to take the package's own capabilities with it, otherwise a
            // revoked package would keep the rights the user just took away.
            if (_settingsService.Current.PluginCustomPermissions.Remove(key))
            {
                removed = true;
            }

            if (removed)
            {
                _settingsService.Save();
            }
        }

        if (removed)
        {
            PermissionsChanged?.Invoke(this, EventArgs.Empty);
        }

        return removed;
    }

    /// <summary>
    /// Normalises a package id to the key used in the settings file. Lower-casing keeps two casing
    /// variants of the same NuGet id from holding two different approvals.
    /// </summary>
    private static string Normalize(string packageId) => packageId.Trim().ToLowerInvariant();

    /// <summary>Compares two id lists, treating every entry as already normalised.</summary>
    private static bool AreEqual(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            if (!string.Equals(
                    PluginCustomPermissions.Normalize(left[index]),
                    right[index],
                    StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
