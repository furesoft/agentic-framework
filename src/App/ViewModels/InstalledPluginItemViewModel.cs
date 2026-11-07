using System;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Plugins.Security;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// List entry for one installed plugin package: what it requires and whether the user approved it.
/// </summary>
/// <remarks>
/// The requirement is read from the package on demand, because it is part of the package content
/// and changes with every version. Only the approval is persisted, so a new version has to be
/// approved again for the capabilities it actually declares.
/// </remarks>
public sealed partial class InstalledPluginItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly IPluginPermissionService _permissions;
    private readonly INuGetPluginLoader _loader;

    private PluginPermission? _required;
    private string? _failure;

    /// <summary>Initializes a new instance of the <see cref="InstalledPluginItemViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="permissions">Service that owns the approved capabilities.</param>
    /// <param name="loader">Loader used to read the requirement from the package.</param>
    /// <param name="package">Installed package this entry describes.</param>
    public InstalledPluginItemViewModel(
        ILocalizationService localization,
        IPluginPermissionService permissions,
        INuGetPluginLoader loader,
        InstalledPluginPackage package)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(package);

        _localization = localization;
        _permissions = permissions;
        _loader = loader;

        PackageId = package.PackageId;
        Version = package.Version;
    }

    /// <summary>Gets the id of the plugin package.</summary>
    public string PackageId { get; }

    /// <summary>Gets the installed version of the plugin package.</summary>
    public string Version { get; }

    /// <summary>Gets the id and version shown as the entry headline.</summary>
    public string DisplayName => $"{PackageId} {Version}";

    /// <summary>
    /// Gets the localized list of capabilities the package requires, or the "not inspected" text
    /// while the requirement is unknown.
    /// </summary>
    public string RequiredText => _required is { } required
        ? Format(required)
        : _localization["PluginManager.Permission.Unknown"];

    /// <summary>Gets the localized approval state, or the reason the requirement is unknown.</summary>
    public string StatusText => _failure
        ?? (_required is { } required
            ? _localization[_permissions.IsGranted(PackageId, required)
                ? "PluginManager.Permission.Approved"
                : "PluginManager.Permission.NotApproved"]
            : _localization["PluginManager.Permission.Unknown"]);

    /// <summary>Gets a value indicating whether the package requires capabilities that are missing.</summary>
    public bool CanGrant => _required is { } required &&
                            required != PluginPermission.None &&
                            !_permissions.IsGranted(PackageId, required);

    /// <summary>Gets a value indicating whether there is an approval to withdraw.</summary>
    public bool CanRevoke => _permissions.GetGranted(PackageId) != PluginPermission.None;

    /// <summary>Reads the requirement from the package and refreshes the text.</summary>
    /// <returns>A task that completes when the requirement is known.</returns>
    [RelayCommand]
    public async Task InspectAsync()
    {
        try
        {
            _required = await _loader.GetRequiredPermissionsAsync(PackageId, Version);
            _failure = null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _required = null;
            _failure = _localization["PluginManager.Permission.InspectFailed"];
        }

        RefreshLocalizedText();
    }

    /// <summary>Approves every capability the package requires.</summary>
    [RelayCommand(CanExecute = nameof(CanGrant))]
    private void Grant()
    {
        if (_required is not { } required)
        {
            return;
        }

        _permissions.Grant(PackageId, required);
        RefreshLocalizedText();
    }

    /// <summary>Withdraws the approval of this package.</summary>
    [RelayCommand(CanExecute = nameof(CanRevoke))]
    private void Revoke()
    {
        _permissions.Revoke(PackageId);
        RefreshLocalizedText();
    }

    /// <summary>Notifies the bound view that the localized texts changed.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(RequiredText));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(CanGrant));
        OnPropertyChanged(nameof(CanRevoke));
        GrantCommand.NotifyCanExecuteChanged();
        RevokeCommand.NotifyCanExecuteChanged();
    }

    private string Format(PluginPermission permissions)
    {
        var names = PluginPermissions.Split(permissions);

        return names.Count == 0
            ? _localization["PluginManager.Permission.None"]
            : string.Join(", ", names.Select(name => _localization["PluginManager.Permission." + name]));
    }
}
