using System;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One capability row of the inline quick-access panel in the plugin manager.
/// </summary>
/// <remarks>
/// The row is generated from the package declaration, so a package that declares nothing yields no
/// row at all. Unlike the dialog, this panel is a shortcut: a click persists right away. Custom
/// rights carry the wording the package supplied, which is never translated by the host.
/// </remarks>
public sealed partial class InstalledPluginPermissionRowViewModel : ObservableObject
{
    private readonly IPluginPermissionService _permissions;
    private readonly PluginPermission _capability;
    private readonly string? _customId;
    private bool _isGranted;

    /// <summary>Initializes a new instance of the <see cref="InstalledPluginPermissionRowViewModel"/> class.</summary>
    /// <param name="permissions">Service that owns the approvals.</param>
    /// <param name="packageId">Package the row belongs to.</param>
    /// <param name="label">Localized capability name, or the name the package supplied.</param>
    /// <param name="description">Localized explanation, or the text the package supplied.</param>
    /// <param name="isCustom">Whether the right is declared by the package.</param>
    /// <param name="isDestructive">Whether the package marked the right as destructive.</param>
    /// <param name="capability">Fixed capability, or <see cref="PluginPermission.None"/>.</param>
    /// <param name="customId">Custom id, or <see langword="null"/> for a fixed capability.</param>
    /// <param name="isGranted">Whether the right is approved right now.</param>
    public InstalledPluginPermissionRowViewModel(
        IPluginPermissionService permissions,
        string packageId,
        string label,
        string? description,
        bool isCustom,
        bool isDestructive,
        PluginPermission capability,
        string? customId,
        bool isGranted)
    {
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentException.ThrowIfNullOrWhiteSpace(packageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);

        _permissions = permissions;
        _capability = capability;
        _customId = customId;
        _isGranted = isGranted;

        PackageId = packageId;
        Label = label;
        Description = description;
        IsCustom = isCustom;
        IsDestructive = isDestructive;
    }

    /// <summary>Gets the package the row belongs to.</summary>
    public string PackageId { get; }

    /// <summary>Gets the capability name shown next to the checkbox.</summary>
    public string Label { get; }

    /// <summary>Gets the explanation shown below the name.</summary>
    public string? Description { get; }

    /// <summary>Gets a value indicating whether an explanation is present.</summary>
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    /// <summary>Gets a value indicating whether the right is declared by the package.</summary>
    public bool IsCustom { get; }

    /// <summary>Gets a value indicating whether the right lets the package change or delete data.</summary>
    public bool IsDestructive { get; }

    /// <summary>Gets or sets a value indicating whether the right is approved; a change persists immediately.</summary>
    public bool IsGranted
    {
        get => _isGranted;
        set
        {
            if (_isGranted == value)
            {
                return;
            }

            _isGranted = value;
            Persist(value);
            OnPropertyChanged();
        }
    }

    /// <summary>Re-reads the approval from the service, for a change the row did not make itself.</summary>
    public void RefreshGranted()
    {
        var granted = IsCustom && !string.IsNullOrWhiteSpace(_customId)
            ? _permissions.GetGrantedCustom(PackageId)
                  .Contains(_customId, StringComparer.OrdinalIgnoreCase)
            : _permissions.GetGranted(PackageId).HasFlag(_capability);

        if (_isGranted == granted)
        {
            return;
        }

        _isGranted = granted;
        OnPropertyChanged(nameof(IsGranted));
    }

    private void Persist(bool granted)
    {
        if (IsCustom)
        {
            if (string.IsNullOrWhiteSpace(_customId))
            {
                return;
            }

            var current = _permissions.GetGrantedCustom(PackageId);
            var updated = new System.Collections.Generic.List<string>(current);

            if (granted)
            {
                if (!updated.Contains(_customId, StringComparer.OrdinalIgnoreCase))
                {
                    updated.Add(_customId);
                }
            }
            else
            {
                updated.RemoveAll(id => string.Equals(id, _customId, StringComparison.OrdinalIgnoreCase));
            }

            _permissions.SetGrantedCustom(PackageId, updated);
            return;
        }

        var currentCapabilities = _permissions.GetGranted(PackageId);
        var nextCapabilities = granted
            ? currentCapabilities | _capability
            : currentCapabilities & ~_capability;

        if (nextCapabilities == currentCapabilities)
        {
            return;
        }

        _permissions.SetGranted(PackageId, nextCapabilities);
    }
}
