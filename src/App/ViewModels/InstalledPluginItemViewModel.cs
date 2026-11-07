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
/// List entry for one installed plugin package: what it requires, whether the user approved it and
/// whether the package is currently loaded.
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
    private string? _actionFailure;
    private bool _isActive;
    private bool _isBusy;
    private bool _isConfirmingUninstall;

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

        // The package may already be active, so the state is read from the loader instead of
        // assumed; the page view model keeps it current through RefreshState().
        _isActive = IsLoaded();
    }

    /// <summary>Raised after the package was removed from disk.</summary>
    public event EventHandler? PackageRemoved;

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

    /// <summary>Gets a value indicating whether the package is currently loaded.</summary>
    public bool IsActive => _isActive;

    /// <summary>Gets a value indicating whether a load, unload or uninstall is running.</summary>
    public bool IsBusy => _isBusy;

    /// <summary>Gets a value indicating whether the activation can be toggled right now.</summary>
    public bool CanToggle => !_isBusy;

    /// <summary>Gets a value indicating whether the package can be uninstalled right now.</summary>
    public bool CanUninstall => !_isBusy;

    /// <summary>Gets a value indicating whether the uninstall confirmation is open.</summary>
    public bool ShowUninstallConfirm => _isConfirmingUninstall;

    /// <summary>Gets the localized label of the activation toggle.</summary>
    public string ToggleLabel => _localization[
        _isActive ? "PluginManager.Deactivate" : "PluginManager.Activate"];

    /// <summary>Gets the localized activation state.</summary>
    public string ActivationText => _localization[
        _isActive ? "PluginManager.Active" : "PluginManager.Inactive"];

    /// <summary>Gets the localized label of the uninstall button.</summary>
    public string UninstallLabel => _localization["PluginManager.Uninstall"];

    /// <summary>Gets the localized uninstall question.</summary>
    public string UninstallConfirmText => _localization["PluginManager.UninstallConfirm"];

    /// <summary>Gets the localized label of the confirming button.</summary>
    public string ConfirmLabel => _localization["PluginManager.Confirm"];

    /// <summary>Gets the localized label of the cancelling button.</summary>
    public string CancelLabel => _localization["PluginManager.Cancel"];

    /// <summary>Gets a value indicating whether a load, unload or uninstall failure is shown.</summary>
    public bool HasActionFailure => _actionFailure is not null;

    /// <summary>Gets the localized message of the last load, unload or uninstall failure.</summary>
    public string ActionFailureText => _actionFailure ?? string.Empty;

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

    /// <summary>Loads the package or unloads it again, depending on its current state.</summary>
    /// <returns>A task that completes when the runtime toggle finished.</returns>
    [RelayCommand(CanExecute = nameof(CanToggle))]
    private async Task ToggleActivationAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        _actionFailure = null;
        RefreshState();

        try
        {
            if (_isActive)
            {
                await _loader.UnloadAsync(PackageId);
            }
            else
            {
                await _loader.LoadAsync(PackageId, Version);
            }
        }
        catch (PluginPermissionDeniedException)
        {
            _actionFailure = _localization["PluginManager.ActivationNeedsApproval"];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _actionFailure = _localization.Get("PluginManager.ActionFailed", exception.Message);
        }
        finally
        {
            _isBusy = false;
        }

        RefreshState();
    }

    /// <summary>Opens the inline confirmation before the package is removed from disk.</summary>
    [RelayCommand(CanExecute = nameof(CanUninstall))]
    private void RequestUninstall()
    {
        _isConfirmingUninstall = true;
        OnPropertyChanged(nameof(ShowUninstallConfirm));
    }

    /// <summary>Closes the inline confirmation without removing anything.</summary>
    [RelayCommand]
    private void CancelUninstall()
    {
        _isConfirmingUninstall = false;
        OnPropertyChanged(nameof(ShowUninstallConfirm));
    }

    /// <summary>Unloads the package, removes it from disk and raises <see cref="PackageRemoved"/>.</summary>
    /// <returns>A task that completes when the package is gone.</returns>
    [RelayCommand(CanExecute = nameof(CanUninstall))]
    private async Task ConfirmUninstallAsync()
    {
        if (_isBusy)
        {
            return;
        }

        _isBusy = true;
        _actionFailure = null;
        RefreshState();

        var removed = false;

        try
        {
            // UninstallAsync unloads first, so an active package never loses its files under a live
            // composition.
            removed = await _loader.UninstallAsync(PackageId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _actionFailure = _localization.Get("PluginManager.ActionFailed", exception.Message);
        }
        finally
        {
            _isBusy = false;
            _isConfirmingUninstall = false;
        }

        RefreshState();

        if (removed)
        {
            PackageRemoved?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            _actionFailure = _localization["PluginManager.UninstallFailed"];
            OnPropertyChanged(nameof(HasActionFailure));
            OnPropertyChanged(nameof(ActionFailureText));
        }
    }

    /// <summary>Re-reads the activation state from the loader and notifies the bound view.</summary>
    public void RefreshState()
    {
        _isActive = IsLoaded();

        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(IsBusy));
        OnPropertyChanged(nameof(CanToggle));
        OnPropertyChanged(nameof(CanUninstall));
        OnPropertyChanged(nameof(ShowUninstallConfirm));
        OnPropertyChanged(nameof(ToggleLabel));
        OnPropertyChanged(nameof(ActivationText));
        OnPropertyChanged(nameof(HasActionFailure));
        OnPropertyChanged(nameof(ActionFailureText));
        ToggleActivationCommand.NotifyCanExecuteChanged();
        RequestUninstallCommand.NotifyCanExecuteChanged();
        ConfirmUninstallCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Notifies the bound view that the localized texts changed.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(RequiredText));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(CanGrant));
        OnPropertyChanged(nameof(CanRevoke));
        OnPropertyChanged(nameof(ToggleLabel));
        OnPropertyChanged(nameof(ActivationText));
        OnPropertyChanged(nameof(UninstallLabel));
        OnPropertyChanged(nameof(UninstallConfirmText));
        OnPropertyChanged(nameof(ConfirmLabel));
        OnPropertyChanged(nameof(CancelLabel));
        OnPropertyChanged(nameof(ActionFailureText));
        GrantCommand.NotifyCanExecuteChanged();
        RevokeCommand.NotifyCanExecuteChanged();
    }

    private bool IsLoaded() => _loader.LoadedPlugins.Any(loaded =>
        string.Equals(loaded.PackageId, PackageId, StringComparison.OrdinalIgnoreCase));

    private string Format(PluginPermission permissions)
    {
        var names = PluginPermissions.Split(permissions);

        return names.Count == 0
            ? _localization["PluginManager.Permission.None"]
            : string.Join(", ", names.Select(name => _localization["PluginManager.Permission." + name]));
    }
}
