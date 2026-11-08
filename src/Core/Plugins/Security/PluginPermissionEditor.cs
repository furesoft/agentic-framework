using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Security;

/// <summary>
/// State of the permission dialog: the rows the user sees, the pending decision and the actions
/// behind the dialog buttons.
/// </summary>
/// <remarks>
/// The editor is UI-free on purpose. It holds no reference to a control, so the pending state —
/// "nothing applied yet", "all withdrawn", "cancelled" — can be unit tested without an Avalonia
/// application. Persisting only happens in <see cref="Apply"/>, which is what makes
/// <see cref="Cancel"/> restore the previous approval.
/// </remarks>
public sealed class PluginPermissionEditor : INotifyPropertyChanged
{
    /// <summary>Every row of the dialog: fixed capabilities first, then the package's own.</summary>
    private readonly List<PluginPermissionToggle> _toggles = [];

    /// <summary>Initializes a new instance of the <see cref="PluginPermissionEditor"/> class.</summary>
    /// <param name="request">What the package declares and what is approved right now.</param>
    /// <param name="localization">Localization service for the host's own texts.</param>
    public PluginPermissionEditor(
        PluginPermissionDialogRequest request,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(localization);

        PackageId = request.PackageId;
        Version = request.Version;
        Author = request.Author;
        Description = request.Description;
        InvalidCustomPermissionIds = request.Declaration.InvalidCustomPermissionIds;

        var grantedCapabilities = request.GrantedCapabilities;
        var grantedCustom = new HashSet<string>(
            PluginCustomPermissions.NormalizeSet(request.GrantedCustomIds),
            StringComparer.Ordinal);

        // Fixed capabilities come first and only appear when the package actually declares them,
        // so the dialog never grows three rows that mean nothing for a given package.
        foreach (var capability in PluginPermissions.Split(request.Declaration.Capabilities))
        {
            AddToggle(new PluginPermissionToggle(
                label: localization["PluginManager.Permission." + capability],
                description: localization["PluginManager.Permission." + capability + ".Hint"],
                isCustom: false,
                isDestructive: false,
                capability: capability,
                customId: null,
                isGranted: grantedCapabilities.HasFlag(capability)));
        }

        foreach (var custom in request.Declaration.CustomPermissions)
        {
            AddToggle(new PluginPermissionToggle(
                label: custom.DisplayName,
                description: custom.Description,
                isCustom: true,
                isDestructive: custom.IsDestructive,
                capability: PluginPermission.None,
                customId: custom.Id,
                isGranted: grantedCustom.Contains(PluginCustomPermissions.Normalize(custom.Id))));
        }

        Title = localization.Get("Plugin.Permission.Dialog.Title", PackageId);
        VersionText = localization.Get("Plugin.Permission.Dialog.Version", Version);
        BuiltInHeading = localization["Plugin.Permission.Dialog.BuiltInHeading"];
        CustomHeading = localization["Plugin.Permission.Dialog.CustomHeading"];
        CustomNotice = localization["Plugin.Permission.Dialog.CustomNotice"];
        DestructiveLabel = localization["Plugin.Permission.Dialog.Destructive"];
        EmptyText = localization["Plugin.Permission.Dialog.None"];
        InvalidText = localization.Get(
            "Plugin.Permission.Dialog.Invalid",
            string.Join(", ", InvalidCustomPermissionIds));
        DirtyText = localization["Plugin.Permission.Dialog.Dirty"];
        ApplyLabel = localization["Plugin.Permission.Dialog.Apply"];
        CancelLabel = localization["Plugin.Permission.Dialog.Cancel"];
        RevokeAllLabel = localization["Plugin.Permission.Dialog.RevokeAll"];
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Gets the NuGet package id.</summary>
    public string PackageId { get; }

    /// <summary>Gets the installed version of the package.</summary>
    public string Version { get; }

    /// <summary>Gets the package author, when the installer knew one.</summary>
    public string? Author { get; }

    /// <summary>Gets the package description, when the installer knew one.</summary>
    public string? Description { get; }

    /// <summary>Gets a value indicating whether an author is shown.</summary>
    public bool HasAuthor => !string.IsNullOrWhiteSpace(Author);

    /// <summary>Gets a value indicating whether a description is shown.</summary>
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    /// <summary>Gets the custom ids the package declared that had to be rejected.</summary>
    public IReadOnlyList<string> InvalidCustomPermissionIds { get; }

    /// <summary>Gets a value indicating whether any declaration was rejected.</summary>
    public bool HasInvalidDeclarations => InvalidCustomPermissionIds.Count > 0;

    /// <summary>Gets the rows of the dialog.</summary>
    public IReadOnlyList<PluginPermissionToggle> Toggles => _toggles;

    /// <summary>Gets a value indicating whether the package declares anything at all.</summary>
    public bool HasToggles => _toggles.Count > 0;

    /// <summary>Gets a value indicating whether the pending decision differs from the approval.</summary>
    public bool IsDirty => _toggles.Any(static toggle => toggle.IsChanged);

    /// <summary>Gets a value indicating whether anything is approved right now.</summary>
    public bool HasAnyGrant =>
        _toggles.Any(static toggle => toggle.InitiallyGranted);

    /// <summary>Gets the localized dialog title.</summary>
    public string Title { get; }

    /// <summary>Gets the localized version line.</summary>
    public string VersionText { get; }

    /// <summary>Gets the localized heading above the fixed capabilities.</summary>
    public string BuiltInHeading { get; }

    /// <summary>Gets the localized heading above the package's own capabilities.</summary>
    public string CustomHeading { get; }

    /// <summary>Gets the localized note that the package supplies its own wording.</summary>
    public string CustomNotice { get; }

    /// <summary>Gets the localized marker for destructive capabilities.</summary>
    public string DestructiveLabel { get; }

    /// <summary>Gets the localized empty state.</summary>
    public string EmptyText { get; }

    /// <summary>Gets the localized warning about rejected declarations.</summary>
    public string InvalidText { get; }

    /// <summary>Gets the localized hint that changes are still open.</summary>
    public string DirtyText { get; }

    /// <summary>Gets the localized label of the applying button.</summary>
    public string ApplyLabel { get; }

    /// <summary>Gets the localized label of the cancelling button.</summary>
    public string CancelLabel { get; }

    /// <summary>Gets the localized label of the button that withdraws everything.</summary>
    public string RevokeAllLabel { get; }

    /// <summary>Gets the decision the dialog currently represents.</summary>
    public PluginPermissionSelection Selection
    {
        get
        {
            var capabilities = PluginPermission.None;
            var customIds = new List<string>();

            foreach (var toggle in _toggles)
            {
                if (!toggle.IsGranted)
                {
                    continue;
                }

                if (toggle.IsCustom)
                {
                    if (!string.IsNullOrWhiteSpace(toggle.CustomId))
                    {
                        customIds.Add(toggle.CustomId);
                    }
                }
                else
                {
                    capabilities |= toggle.Capability;
                }
            }

            return new PluginPermissionSelection(capabilities, customIds);
        }
    }

    /// <summary>Persists the selection the dialog currently represents.</summary>
    /// <param name="permissions">Service that owns the approvals.</param>
    /// <returns>The selection that was persisted.</returns>
    public PluginPermissionSelection Apply(IPluginPermissionService permissions)
    {
        ArgumentNullException.ThrowIfNull(permissions);

        var selection = Selection;

        permissions.SetGranted(PackageId, selection.Capabilities);
        permissions.SetGrantedCustom(PackageId, selection.CustomIds);

        return selection;
    }

    /// <summary>Restores the approval the dialog was opened with and drops every pending change.</summary>
    public void Cancel()
    {
        foreach (var toggle in _toggles)
        {
            toggle.IsGranted = toggle.InitiallyGranted;
        }
    }

    /// <summary>Switches every row off, which withdraws the whole approval once applied.</summary>
    public void RevokeAll()
    {
        foreach (var toggle in _toggles)
        {
            toggle.IsGranted = false;
        }
    }

    /// <summary>Sets every row of a kind on or off, which is how the "select all" shortcuts work.</summary>
    /// <param name="isCustom">Whether the custom capabilities are addressed.</param>
    /// <param name="isGranted">The value to set.</param>
    public void SetAll(bool isCustom, bool isGranted)
    {
        foreach (var toggle in _toggles.Where(toggle => toggle.IsCustom == isCustom))
        {
            toggle.IsGranted = isGranted;
        }
    }

    private void AddToggle(PluginPermissionToggle toggle)
    {
        toggle.PropertyChanged += OnTogglePropertyChanged;
        _toggles.Add(toggle);
    }

    private void OnTogglePropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(PluginPermissionToggle.IsChanged))
        {
            OnPropertyChanged(nameof(IsDirty));
        }

        OnPropertyChanged(nameof(Selection));
    }

    private void OnPropertyChanged(string name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
