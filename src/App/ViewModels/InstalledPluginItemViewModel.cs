using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    /// <summary>
    /// Fragments that mark a setting name as a secret. Values are stored in plain text, so a secret
    /// is rejected here and points at the encrypted profile storage instead.
    /// </summary>
    private static readonly string[] SecretKeyFragments =
    [
        "apikey",
        "api_key",
        "api-key",
        "password",
        "passwort",
        "secret",
        "token",
    ];

    private readonly ILocalizationService _localization;
    private readonly IPluginPermissionService _permissions;
    private readonly IPluginSettingsService _pluginSettings;
    private readonly INuGetPluginLoader _loader;

    private PluginPermission? _required;
    private string? _failure;
    private string? _actionFailure;
    private string? _settingsFailure;
    private bool _isActive;
    private bool _isBusy;
    private bool _isConfirmingUninstall;
    private bool _isSettingsOpen;
    private string _newSettingKey = string.Empty;
    private string _newSettingValue = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="InstalledPluginItemViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="permissions">Service that owns the approved capabilities.</param>
    /// <param name="pluginSettings">Service that owns the persisted configuration values.</param>
    /// <param name="loader">Loader used to read the requirement from the package.</param>
    /// <param name="package">Installed package this entry describes.</param>
    public InstalledPluginItemViewModel(
        ILocalizationService localization,
        IPluginPermissionService permissions,
        IPluginSettingsService pluginSettings,
        INuGetPluginLoader loader,
        InstalledPluginPackage package)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentNullException.ThrowIfNull(pluginSettings);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(package);

        _localization = localization;
        _permissions = permissions;
        _pluginSettings = pluginSettings;
        _loader = loader;

        PackageId = package.PackageId;
        Version = package.Version;

        Settings.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasSettings));

        // The package may already be active, so the state is read from the loader instead of
        // assumed; the page view model keeps it current through RefreshState().
        _isActive = IsLoaded();

        ReloadSettings();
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

    /// <summary>Gets the configuration values the user set for this package.</summary>
    public ObservableCollection<PluginSettingEntryViewModel> Settings { get; } = [];

    /// <summary>Gets a value indicating whether any configuration value is set.</summary>
    public bool HasSettings => Settings.Count > 0;

    /// <summary>Gets or sets a value indicating whether the per-plugin settings panel is open.</summary>
    public bool IsSettingsOpen
    {
        get => _isSettingsOpen;
        set
        {
            if (_isSettingsOpen == value)
            {
                return;
            }

            _isSettingsOpen = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SettingsToggleLabel));
            OnPropertyChanged(nameof(ShowGrantShortcut));
            OnPropertyChanged(nameof(ShowRevokeShortcut));
        }
    }

    /// <summary>Gets the localized label of the button that opens the settings panel.</summary>
    public string SettingsToggleLabel => _localization[
        _isSettingsOpen ? "PluginManager.Settings.Close" : "PluginManager.Settings.Open"];

    /// <summary>Gets the localized heading above the capability toggles.</summary>
    public string PermissionsHeading => _localization["PluginManager.Settings.PermissionsHeading"];

    /// <summary>Gets the localized heading above the configuration values.</summary>
    public string ConfigHeading => _localization["PluginManager.Settings.ConfigHeading"];

    /// <summary>Gets the localized label of the file system capability.</summary>
    public string FileSystemLabel => _localization["PluginManager.Permission.FileSystem"];

    /// <summary>Gets the localized label of the network capability.</summary>
    public string NetworkLabel => _localization["PluginManager.Permission.Network"];

    /// <summary>Gets the localized label of the system capability.</summary>
    public string SystemLabel => _localization["PluginManager.Permission.System"];

    /// <summary>Gets the localized note about how configuration values are stored.</summary>
    public string SettingsHint => _localization["PluginManager.Settings.Hint"];

    /// <summary>Gets the localized empty-state text of the configuration list.</summary>
    public string SettingsEmpty => _localization["PluginManager.Settings.Empty"];

    /// <summary>Gets the localized placeholder of the name field.</summary>
    public string KeyPlaceholder => _localization["PluginManager.Settings.KeyPlaceholder"];

    /// <summary>Gets the localized placeholder of the value field.</summary>
    public string ValuePlaceholder => _localization["PluginManager.Settings.ValuePlaceholder"];

    /// <summary>Gets the localized label of the button that adds a configuration value.</summary>
    public string AddSettingLabel => _localization["PluginManager.Settings.Add"];

    /// <summary>Gets a value indicating whether a configuration problem is shown.</summary>
    public bool HasSettingsFailure => _settingsFailure is not null;

    /// <summary>Gets the localized message of the last configuration problem.</summary>
    public string SettingsFailureText => _settingsFailure ?? string.Empty;

    /// <summary>Gets or sets the name of the value that is about to be added.</summary>
    public string NewSettingKey
    {
        get => _newSettingKey;
        set
        {
            if (string.Equals(_newSettingKey, value, StringComparison.Ordinal))
            {
                return;
            }

            _newSettingKey = value ?? string.Empty;
            OnPropertyChanged();
        }
    }

    /// <summary>Gets or sets the value that is about to be added.</summary>
    public string NewSettingValue
    {
        get => _newSettingValue;
        set
        {
            if (string.Equals(_newSettingValue, value, StringComparison.Ordinal))
            {
                return;
            }

            _newSettingValue = value ?? string.Empty;
            OnPropertyChanged();
        }
    }

    /// <summary>
    /// Gets a value indicating whether the quick "approve everything" button is shown. The panel
    /// carries the same decision per capability, so the shortcut only appears while it is closed.
    /// </summary>
    public bool ShowGrantShortcut => !_isSettingsOpen && CanGrant;

    /// <summary>Gets a value indicating whether the quick "withdraw everything" button is shown.</summary>
    public bool ShowRevokeShortcut => !_isSettingsOpen && CanRevoke;

    /// <summary>Gets a value indicating whether the package requires file system access.</summary>
    public bool RequiresFileSystem => Requires(PluginPermission.FileSystem);

    /// <summary>Gets a value indicating whether the package requires network access.</summary>
    public bool RequiresNetwork => Requires(PluginPermission.Network);

    /// <summary>Gets a value indicating whether the package requires system access.</summary>
    public bool RequiresSystem => Requires(PluginPermission.System);

    /// <summary>Gets or sets a value indicating whether file system access is approved.</summary>
    public bool GrantFileSystem
    {
        get => IsGranted(PluginPermission.FileSystem);
        set => SetPermission(PluginPermission.FileSystem, value);
    }

    /// <summary>Gets or sets a value indicating whether network access is approved.</summary>
    public bool GrantNetwork
    {
        get => IsGranted(PluginPermission.Network);
        set => SetPermission(PluginPermission.Network, value);
    }

    /// <summary>Gets or sets a value indicating whether system access is approved.</summary>
    public bool GrantSystem
    {
        get => IsGranted(PluginPermission.System);
        set => SetPermission(PluginPermission.System, value);
    }

    /// <summary>Opens or closes the per-plugin settings panel.</summary>
    [RelayCommand]
    private void ToggleSettings()
    {
        IsSettingsOpen = !_isSettingsOpen;
        _settingsFailure = null;
        OnPropertyChanged(nameof(HasSettingsFailure));
        OnPropertyChanged(nameof(SettingsFailureText));
    }

    /// <summary>Adds the configuration value the user typed into the entry fields.</summary>
    [RelayCommand]
    private void AddSetting()
    {
        var key = _newSettingKey.Trim();

        if (key.Length == 0)
        {
            _settingsFailure = _localization["PluginManager.Settings.KeyRequired"];
            OnPropertyChanged(nameof(HasSettingsFailure));
            OnPropertyChanged(nameof(SettingsFailureText));
            return;
        }

        if (LooksLikeSecret(key))
        {
            _settingsFailure = _localization["PluginManager.Settings.SecretRejected"];
            OnPropertyChanged(nameof(HasSettingsFailure));
            OnPropertyChanged(nameof(SettingsFailureText));
            return;
        }

        _pluginSettings.Set(PackageId, key, _newSettingValue);
        _settingsFailure = null;
        NewSettingKey = string.Empty;
        NewSettingValue = string.Empty;
        ReloadSettings();
    }

    /// <summary>Rebuilds the configuration list from the persisted values.</summary>
    private void ReloadSettings()
    {
        foreach (var entry in Settings)
        {
            entry.Removed -= OnSettingRemoved;
        }

        Settings.Clear();

        var values = _pluginSettings.GetSettings(PackageId)
            .OrderBy(static pair => pair.Key, StringComparer.OrdinalIgnoreCase);

        foreach (var pair in values)
        {
            var entry = new PluginSettingEntryViewModel(
                _pluginSettings,
                _localization,
                PackageId,
                pair.Key,
                pair.Value);

            entry.Removed += OnSettingRemoved;
            Settings.Add(entry);
        }
    }

    private void OnSettingRemoved(object? sender, EventArgs args)
    {
        if (sender is PluginSettingEntryViewModel entry)
        {
            entry.Removed -= OnSettingRemoved;
        }

        ReloadSettings();
    }

    private static bool LooksLikeSecret(string key)
    {
        var normalized = key.Replace(" ", string.Empty, StringComparison.Ordinal);

        return SecretKeyFragments.Any(fragment =>
            normalized.Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }

    private bool Requires(PluginPermission capability) =>
        _required is { } required && required.HasFlag(capability);

    private bool IsGranted(PluginPermission capability) =>
        _permissions.GetGranted(PackageId).HasFlag(capability);

    private void SetPermission(PluginPermission capability, bool granted)
    {
        var current = _permissions.GetGranted(PackageId);
        var updated = granted ? current | capability : current & ~capability;

        if (updated == current)
        {
            return;
        }

        _permissions.SetGranted(PackageId, updated);
        OnPermissionStateChanged();
    }

    private void OnPermissionStateChanged()
    {
        OnPropertyChanged(nameof(GrantFileSystem));
        OnPropertyChanged(nameof(GrantNetwork));
        OnPropertyChanged(nameof(GrantSystem));
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(CanGrant));
        OnPropertyChanged(nameof(CanRevoke));
        OnPropertyChanged(nameof(ShowGrantShortcut));
        OnPropertyChanged(nameof(ShowRevokeShortcut));
        GrantCommand.NotifyCanExecuteChanged();
        RevokeCommand.NotifyCanExecuteChanged();
    }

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
        OnPermissionStateChanged();
        RefreshLocalizedText();
    }

    /// <summary>Withdraws the approval of this package.</summary>
    [RelayCommand(CanExecute = nameof(CanRevoke))]
    private void Revoke()
    {
        _permissions.Revoke(PackageId);
        OnPermissionStateChanged();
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
        OnPropertyChanged(nameof(SettingsToggleLabel));
        OnPropertyChanged(nameof(PermissionsHeading));
        OnPropertyChanged(nameof(ConfigHeading));
        OnPropertyChanged(nameof(FileSystemLabel));
        OnPropertyChanged(nameof(NetworkLabel));
        OnPropertyChanged(nameof(SystemLabel));
        OnPropertyChanged(nameof(SettingsHint));
        OnPropertyChanged(nameof(SettingsEmpty));
        OnPropertyChanged(nameof(KeyPlaceholder));
        OnPropertyChanged(nameof(ValuePlaceholder));
        OnPropertyChanged(nameof(AddSettingLabel));
        OnPropertyChanged(nameof(SettingsFailureText));
        OnPropertyChanged(nameof(ShowGrantShortcut));
        OnPropertyChanged(nameof(ShowRevokeShortcut));
        OnPropertyChanged(nameof(RequiresFileSystem));
        OnPropertyChanged(nameof(RequiresNetwork));
        OnPropertyChanged(nameof(RequiresSystem));
        GrantCommand.NotifyCanExecuteChanged();
        RevokeCommand.NotifyCanExecuteChanged();

        ReloadSettings();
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
