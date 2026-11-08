using System;
using System.Collections.Generic;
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
/// List entry for one hit of a NuGet search in the marketplace, including the install action.
/// </summary>
/// <remarks>
/// The search result carries optional metadata only, so every derived text is nullable-safe and
/// guarded by a matching <c>Has…</c> flag. All text is localized on demand, because the feed data
/// itself is language neutral.
/// </remarks>
public sealed partial class MarketplacePackageItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly INuGetPluginLoader _loader;
    private readonly IPluginPermissionService _permissions;
    private readonly string? _authors;
    private readonly long? _downloadCount;
    private readonly DateTimeOffset? _published;

    private PluginPermission? _pendingPermissions;
    private IReadOnlyList<string> _pendingCustomPermissions = [];
    private string? _failure;

    /// <summary>Initializes a new instance of the <see cref="MarketplacePackageItemViewModel"/> class.</summary>
    /// <param name="localization">Localization service.</param>
    /// <param name="loader">Loader that installs and activates the package.</param>
    /// <param name="permissions">Service that owns the approved capabilities.</param>
    /// <param name="package">Package the feed returned.</param>
    public MarketplacePackageItemViewModel(
        ILocalizationService localization,
        INuGetPluginLoader loader,
        IPluginPermissionService permissions,
        NuGetPluginPackage package)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentNullException.ThrowIfNull(package);

        _localization = localization;
        _loader = loader;
        _permissions = permissions;

        PackageId = package.PackageId;
        Version = package.Version;
        Title = string.IsNullOrWhiteSpace(package.Title) ? package.PackageId : package.Title;
        Description = string.IsNullOrWhiteSpace(package.Description) ? null : package.Description;
        IsPrerelease = package.IsPrerelease;

        _authors = string.IsNullOrWhiteSpace(package.Authors) ? null : package.Authors;
        _downloadCount = package.DownloadCount;
        _published = package.Published;

        // A package that is already active stays active after a new search, so the entry shows its
        // state instead of offering the install button again.
        IsActive = _loader.LoadedPlugins.Any(
            loaded => string.Equals(loaded.PackageId, PackageId, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Gets the NuGet package id.</summary>
    public string PackageId { get; }

    /// <summary>Gets the version the search resolved to.</summary>
    public string Version { get; }

    /// <summary>Gets the headline: the package title, falling back to the package id.</summary>
    public string Title { get; }

    /// <summary>Gets the package description, when the feed published one.</summary>
    public string? Description { get; }

    /// <summary>Gets a value indicating whether <see cref="Description"/> is available.</summary>
    public bool HasDescription => Description is not null;

    /// <summary>Gets a value indicating whether the version is a prerelease.</summary>
    public bool IsPrerelease { get; }

    /// <summary>Gets the localized description of the version, for example <c>Version 1.2.3</c>.</summary>
    public string VersionText => _localization.Get("Marketplace.Version", Version);

    /// <summary>Gets the localized prerelease badge.</summary>
    public string PrereleaseText => _localization["Marketplace.Prerelease.Badge"];

    /// <summary>Gets the localized author line, or an empty string when the feed has no authors.</summary>
    public string AuthorsText => _authors is null
        ? string.Empty
        : _localization.Get("Marketplace.Authors", _authors);

    /// <summary>Gets a value indicating whether <see cref="AuthorsText"/> carries a value.</summary>
    public bool HasAuthors => _authors is not null;

    /// <summary>Gets the localized download count, or an empty string when the feed has none.</summary>
    public string DownloadsText => _downloadCount is { } downloads
        ? _localization.Get("Marketplace.Downloads", downloads.ToString("N0", _localization.CurrentCulture))
        : string.Empty;

    /// <summary>Gets a value indicating whether <see cref="DownloadsText"/> carries a value.</summary>
    public bool HasDownloads => _downloadCount is not null;

    /// <summary>Gets the localized publication date, or an empty string when the feed has none.</summary>
    public string PublishedText => _published is { } published
        ? _localization.Get("Marketplace.Published", published.LocalDateTime.ToString("d", _localization.CurrentCulture))
        : string.Empty;

    /// <summary>Gets a value indicating whether <see cref="PublishedText"/> carries a value.</summary>
    public bool HasPublished => _published is not null;

    /// <summary>Gets a value indicating whether the package is installed and activated.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Gets a value indicating whether an install is running right now.</summary>
    public bool IsInstalling { get; private set; }

    /// <summary>Gets a value indicating whether the install button is usable.</summary>
    public bool CanInstall => !IsActive && !IsInstalling;

    /// <summary>Gets the localized install button label.</summary>
    public string InstallLabel => IsInstalling
        ? _localization["Marketplace.Installing"]
        : IsActive
            ? _localization["Marketplace.Active"]
            : _localization["Marketplace.Install"];

    /// <summary>Gets a value indicating whether the consent panel is open.</summary>
    public bool ShowConsent => !IsActive && (_pendingCustomPermissions.Count > 0
        || (_pendingPermissions is { } pending && pending != PluginPermission.None));

    /// <summary>Gets the localized consent text naming the capabilities the package requires.</summary>
    public string ConsentText
    {
        get
        {
            var parts = new List<string>();

            if (_pendingPermissions is { } pending && pending != PluginPermission.None)
            {
                parts.Add(_localization.Get("Marketplace.Consent", Format(pending)));
            }

            if (_pendingCustomPermissions.Count > 0)
            {
                parts.Add(_localization.Get(
                    "Plugin.Permission.ConsentCustom",
                    string.Join(", ", _pendingCustomPermissions)));
            }

            return string.Join(" ", parts);
        }
    }

    /// <summary>Gets the localized label of the approve button.</summary>
    public string ApproveLabel => _localization["Marketplace.ApproveAndInstall"];

    /// <summary>Gets the localized label of the cancel button.</summary>
    public string CancelLabel => _localization["Marketplace.Cancel"];

    /// <summary>Gets a value indicating whether the last install failed.</summary>
    public bool HasFailure => _failure is not null;

    /// <summary>Gets the localized install failure, or an empty string.</summary>
    public string FailureText => _failure ?? string.Empty;

    /// <summary>Installs and activates the package.</summary>
    /// <returns>A task that completes when the attempt finished.</returns>
    [RelayCommand(CanExecute = nameof(CanInstall))]
    private async Task InstallAsync()
    {
        await ActivateAsync();
    }

    /// <summary>Approves the capabilities the refused package requires and installs it again.</summary>
    /// <returns>A task that completes when the attempt finished.</returns>
    [RelayCommand(CanExecute = nameof(ShowConsent))]
    private async Task ApproveAsync()
    {
        if (_pendingPermissions is { } required)
        {
            _permissions.SetGranted(PackageId, required);
        }

        if (_pendingCustomPermissions.Count > 0)
        {
            _permissions.SetGrantedCustom(PackageId, _pendingCustomPermissions);
        }

        _pendingPermissions = null;
        _pendingCustomPermissions = [];
        RefreshInstallState();

        await ActivateAsync();
    }

    /// <summary>Closes the consent panel without approving anything.</summary>
    [RelayCommand]
    private void DismissConsent()
    {
        _pendingPermissions = null;
        _pendingCustomPermissions = [];
        RefreshInstallState();
    }

    /// <summary>Raises change notifications for every localized text after a culture change.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(VersionText));
        OnPropertyChanged(nameof(PrereleaseText));
        OnPropertyChanged(nameof(AuthorsText));
        OnPropertyChanged(nameof(DownloadsText));
        OnPropertyChanged(nameof(PublishedText));
        OnPropertyChanged(nameof(InstallLabel));
        OnPropertyChanged(nameof(ConsentText));
        OnPropertyChanged(nameof(ApproveLabel));
        OnPropertyChanged(nameof(CancelLabel));
    }

    private async Task ActivateAsync()
    {
        if (IsActive || IsInstalling)
        {
            return;
        }

        IsInstalling = true;
        _failure = null;
        RefreshInstallState();

        try
        {
            await _loader.LoadAsync(PackageId, Version);

            _pendingPermissions = null;
            _pendingCustomPermissions = [];
            IsActive = true;
        }
        catch (PluginPermissionDeniedException denied)
        {
            // The package is installed but not activated: the loader refuses before anything
            // reaches the kernel. Approving and retrying is the only way forward, so the entry
            // asks instead of only reporting.
            _pendingPermissions = denied.Required;
            _pendingCustomPermissions = await DescribeCustomPermissionsAsync(
                denied.MissingCustomPermissions);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _failure = _localization.Get("Marketplace.InstallFailed", exception.Message);
        }
        finally
        {
            IsInstalling = false;
            RefreshInstallState();
        }
    }

    private void RefreshInstallState()
    {
        OnPropertyChanged(nameof(IsActive));
        OnPropertyChanged(nameof(IsInstalling));
        OnPropertyChanged(nameof(CanInstall));
        OnPropertyChanged(nameof(InstallLabel));
        OnPropertyChanged(nameof(ShowConsent));
        OnPropertyChanged(nameof(ConsentText));
        OnPropertyChanged(nameof(HasFailure));
        OnPropertyChanged(nameof(FailureText));
        InstallCommand.NotifyCanExecuteChanged();
        ApproveCommand.NotifyCanExecuteChanged();
    }

    private string Format(PluginPermission permissions)
    {
        var names = PluginPermissions.Split(permissions);

        return names.Count == 0
            ? _localization["PluginManager.Permission.None"]
            : string.Join(", ", names.Select(name => _localization["PluginManager.Permission." + name]));
    }

    /// <summary>
    /// Replaces the missing custom permission ids with the display names the package declares, so
    /// the consent panel names a capability instead of an internal id.
    /// </summary>
    private async Task<IReadOnlyList<string>> DescribeCustomPermissionsAsync(IReadOnlyList<string> missingIds)
    {
        if (missingIds.Count == 0)
        {
            return [];
        }

        var declaration = await _loader.GetDeclarationAsync(PackageId, Version);

        return missingIds.Select(id =>
        {
            foreach (var custom in declaration.CustomPermissions)
            {
                if (string.Equals(custom.Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return custom.DisplayName;
                }
            }

            return id;
        }).ToArray();
    }
}
