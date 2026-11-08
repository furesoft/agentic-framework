using System.Collections.Generic;
using System.ComponentModel;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Security;

/// <summary>
/// One row of the permission dialog: a fixed host capability or a capability the package declares
/// for itself, together with the decision the user has made so far.
/// </summary>
/// <remarks>
/// The toggle only holds the pending decision. Nothing is persisted until the dialog result is
/// applied, which is what makes "cancel" restore the previous state.
/// </remarks>
public sealed class PluginPermissionToggle : INotifyPropertyChanged
{
    private bool _isGranted;

    /// <summary>Initializes a new instance of the <see cref="PluginPermissionToggle"/> class.</summary>
    /// <param name="label">Localized, human readable name of the right.</param>
    /// <param name="description">Localized explanation, or <see langword="null"/>.</param>
    /// <param name="isCustom">Whether the right is declared by the package instead of the host.</param>
    /// <param name="isDestructive">Whether granting the right lets the plugin change or delete data.</param>
    /// <param name="capability">Fixed capability; <see cref="PluginPermission.None"/> for a custom right.</param>
    /// <param name="customId">Custom id; <see langword="null"/> for a fixed capability.</param>
    /// <param name="isGranted">Whether the right is approved right now.</param>
    public PluginPermissionToggle(
        string label,
        string? description,
        bool isCustom,
        bool isDestructive,
        PluginPermission capability,
        string? customId,
        bool isGranted)
    {
        Label = label;
        Description = description;
        IsCustom = isCustom;
        IsDestructive = isDestructive;
        Capability = capability;
        CustomId = customId;
        InitiallyGranted = isGranted;
        _isGranted = isGranted;
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets the localized, human readable name of the right.</summary>
    public string Label { get; }

    /// <summary>Gets the localized explanation of what the right allows, or <see langword="null"/>.</summary>
    public string? Description { get; }

    /// <summary>Gets a value indicating whether the right is declared by the package.</summary>
    public bool IsCustom { get; }

    /// <summary>Gets a value indicating whether granting the right lets the package change or delete data.</summary>
    public bool IsDestructive { get; }

    /// <summary>Gets a value indicating whether an explanation is present.</summary>
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    /// <summary>Gets the fixed capability, or <see cref="PluginPermission.None"/> for a custom right.</summary>
    public PluginPermission Capability { get; }

    /// <summary>Gets the custom id, or <see langword="null"/> for a fixed capability.</summary>
    public string? CustomId { get; }

    /// <summary>Gets a value indicating whether the right was approved when the dialog opened.</summary>
    public bool InitiallyGranted { get; }

    /// <summary>Gets or sets the pending decision of the user.</summary>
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
            OnPropertyChanged(nameof(IsGranted));
            OnPropertyChanged(nameof(IsChanged));
        }
    }

    /// <summary>Gets a value indicating whether the pending decision differs from the previous one.</summary>
    public bool IsChanged => _isGranted != InitiallyGranted;

    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
