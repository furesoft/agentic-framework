using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Shows the plugins that the Semantic Kernel service has registered and the capabilities the
/// installed plugin packages require. Packages can be loaded, unloaded and removed at runtime, so
/// the registered list is rebuilt whenever the loader reports a change.
/// </summary>
public sealed partial class PluginManagerViewModel : ViewModelBase
{
    private readonly ISemanticKernelService _kernel;
    private readonly IPluginPackageManager _packageManager;
    private readonly IPluginPermissionService _permissions;
    private readonly IPluginSettingsService _pluginSettings;
    private readonly INuGetPluginLoader _loader;
    private readonly IPluginPermissionDialogService _permissionDialog;
    private readonly ILocalizationService _localization;
    private readonly EventHandler<CultureChangedEventArgs> _cultureHandler;
    private readonly EventHandler _loadedPluginsHandler;

    /// <summary>Initializes a new instance of the <see cref="PluginManagerViewModel"/> class.</summary>
    /// <param name="kernel">Semantic Kernel service providing the registered plugins.</param>
    /// <param name="packageManager">Package manager providing the installed plugin packages.</param>
    /// <param name="permissions">Service that owns the approved capabilities.</param>
    /// <param name="pluginSettings">Service that owns the per-package configuration values.</param>
    /// <param name="loader">Loader used to read the requirement from a package.</param>
    /// <param name="permissionDialog">Dialog that edits the approval of a package.</param>
    /// <param name="localization">Localization service.</param>
    public PluginManagerViewModel(
        ISemanticKernelService kernel,
        IPluginPackageManager packageManager,
        IPluginPermissionService permissions,
        IPluginSettingsService pluginSettings,
        INuGetPluginLoader loader,
        IPluginPermissionDialogService permissionDialog,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(kernel);
        ArgumentNullException.ThrowIfNull(packageManager);
        ArgumentNullException.ThrowIfNull(permissions);
        ArgumentNullException.ThrowIfNull(pluginSettings);
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentNullException.ThrowIfNull(permissionDialog);
        ArgumentNullException.ThrowIfNull(localization);

        _kernel = kernel;
        _packageManager = packageManager;
        _permissions = permissions;
        _pluginSettings = pluginSettings;
        _loader = loader;
        _permissionDialog = permissionDialog;
        _localization = localization;
        _cultureHandler = OnCultureChanged;
        _loadedPluginsHandler = OnLoadedPluginsChanged;
        _localization.CultureChanged += _cultureHandler;

        // The loader is the single source of truth for what is active: a marketplace install, a
        // toggle on this page or a removal all end up here.
        _loader.LoadedPluginsChanged += _loadedPluginsHandler;

        Plugins.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasPlugins));
        InstalledPlugins.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasInstalledPlugins));

        ReloadRegisteredPlugins();
        ReloadInstalledPackages();

        // Resolve the requirement right away, so the page shows what a package needs before the
        // user approves anything. A failing package reports its own failure and never takes the
        // page down.
        _ = InspectInstalledPackagesAsync();
    }

    /// <summary>Gets the registered plugins.</summary>
    public ObservableCollection<PluginItemViewModel> Plugins { get; } = [];

    /// <summary>Gets the installed plugin packages with their required capabilities.</summary>
    public ObservableCollection<InstalledPluginItemViewModel> InstalledPlugins { get; } = [];

    /// <summary>Gets a value indicating whether any plugin is registered.</summary>
    public bool HasPlugins => Plugins.Count > 0;

    /// <summary>Gets a value indicating whether any plugin package is installed.</summary>
    public bool HasInstalledPlugins => InstalledPlugins.Count > 0;

    /// <summary>Gets the localized page title.</summary>
    public string Title => _localization["PluginManager.Title"];

    /// <summary>Gets the localized page description.</summary>
    public string Description => _localization["PluginManager.Description"];

    /// <summary>Gets the localized hint about startup registration.</summary>
    public string ActivationHint => _localization["PluginManager.ActivationHint"];

    /// <summary>Gets the localized label of the refresh button.</summary>
    public string RefreshLabel => _localization["PluginManager.Refresh"];

    /// <summary>Gets the localized empty-state text.</summary>
    public string EmptyState => _localization["PluginManager.Empty"];

    /// <summary>Gets the localized empty-state text of the installed package list.</summary>
    public string NoInstalledState => _localization["PluginManager.NoInstalled"];

    /// <summary>Gets the localized explanation of the approval model.</summary>
    public string PermissionsHint => _localization["PluginManager.PermissionsHint"];

    /// <summary>Gets the localized plugin count.</summary>
    public string CountText => _localization.Get("PluginManager.Count", Plugins.Count);

    /// <summary>Gets the localized installed package count.</summary>
    public string InstalledCountText => _localization.Get("PluginManager.InstalledCount", InstalledPlugins.Count);

    /// <summary>Rebuilds both lists and re-reads the requirement of every installed package.</summary>
    [RelayCommand]
    private async Task RefreshAsync()
    {
        ReloadRegisteredPlugins();
        ReloadInstalledPackages();
        await InspectInstalledPackagesAsync();
    }

    private async Task InspectInstalledPackagesAsync()
    {
        foreach (var package in InstalledPlugins.ToList())
        {
            await package.InspectAsync();
        }
    }

    private void ReloadRegisteredPlugins()
    {
        var names = _kernel.RegisteredPlugins
            .OrderBy(static name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        Plugins.Clear();

        foreach (var name in names)
        {
            Plugins.Add(new PluginItemViewModel(_localization, name));
        }

        OnPropertyChanged(nameof(CountText));
    }

    private void ReloadInstalledPackages()
    {
        var packages = _packageManager.GetInstalledPackages()
            .OrderBy(static package => package.PackageId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static package => package.Version, StringComparer.OrdinalIgnoreCase)
            .ToList();

        InstalledPlugins.Clear();

        foreach (var package in packages)
        {
            var item = new InstalledPluginItemViewModel(
                _localization,
                _permissions,
                _pluginSettings,
                _loader,
                _permissionDialog,
                package);
            item.PackageRemoved += OnPackageRemoved;
            InstalledPlugins.Add(item);
        }

        OnPropertyChanged(nameof(InstalledCountText));
    }

    private void OnLoadedPluginsChanged(object? sender, EventArgs args)
    {
        ReloadRegisteredPlugins();
        RefreshActivationState();
    }

    private void OnPackageRemoved(object? sender, EventArgs args)
    {
        if (sender is InstalledPluginItemViewModel item)
        {
            item.PackageRemoved -= OnPackageRemoved;
        }

        ReloadInstalledPackages();
        ReloadRegisteredPlugins();

        // Every rebuilt entry starts without a known requirement.
        _ = InspectInstalledPackagesAsync();
    }

    private void RefreshActivationState()
    {
        foreach (var package in InstalledPlugins)
        {
            package.RefreshState();
        }
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs args)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(ActivationHint));
        OnPropertyChanged(nameof(RefreshLabel));
        OnPropertyChanged(nameof(EmptyState));
        OnPropertyChanged(nameof(NoInstalledState));
        OnPropertyChanged(nameof(PermissionsHint));
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(InstalledCountText));

        foreach (var plugin in Plugins)
        {
            plugin.RefreshLocalizedText();
        }

        foreach (var package in InstalledPlugins)
        {
            package.RefreshLocalizedText();
        }
    }
}
