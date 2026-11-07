using System;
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

        // Approving nothing is the same as never having approved: the entry is dropped so the
        // settings file only ever lists capabilities the user actually allowed.
        if (permissions == PluginPermission.None)
        {
            Revoke(packageId);
            return;
        }

        var formatted = PluginPermissions.Format(permissions);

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
    public bool Revoke(string packageId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);

        var key = Normalize(packageId);
        bool removed;

        lock (_sync)
        {
            removed = _settingsService.Current.PluginPermissions.Remove(key);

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
}
