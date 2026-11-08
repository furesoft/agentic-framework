using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Composition.Hosting;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Composition;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Plugins.Marketplace;
using AvaloniaAgentWorkspace.Core.Plugins.Security;
using AvaloniaAgentWorkspace.Core.Plugins.Ui;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class DynamicPluginLoaderTests
{
    [Fact]
    public void PluginsDirectory_UsesConfiguredDataDirectory()
    {
        var dataDirectory = Path.Combine(Path.GetTempPath(), $"aaw-{Guid.NewGuid():N}");

        var loader = CreateLoader(dataDirectory);

        Assert.Equal(
            Path.Combine(Path.GetFullPath(dataDirectory), DynamicPluginLoader.PluginsFolderName),
            loader.PluginsDirectory);
    }

    [Fact]
    public void PluginsDirectory_FallsBackToDefaultDataDirectory()
    {
        var loader = CreateLoader(dataDirectory: null);

        Assert.Equal(
            Path.Combine(AppSettingsService.DefaultDataDirectory, DynamicPluginLoader.PluginsFolderName),
            loader.PluginsDirectory);
    }

    [Fact]
    public void LoadedPlugins_IsEmpty()
    {
        var loader = CreateLoader(dataDirectory: null);

        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task SearchAsync_WithoutTake_ReturnsNoResults()
    {
        var loader = CreateLoader(dataDirectory: null);

        // take = 0 short-circuits before any feed request, so this stays offline.
        var results = await loader.SearchAsync("semantic kernel", take: 0);

        Assert.Empty(results);
    }

    [Theory]
    [InlineData(-1, 20)]
    [InlineData(0, -1)]
    public async Task SearchAsync_NegativePaging_Throws(int skip, int take)
    {
        var loader = CreateLoader(dataDirectory: null);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => loader.SearchAsync("semantic kernel", skip, take));
    }

    [Fact]
    public async Task SearchAsync_NullQuery_Throws()
    {
        var loader = CreateLoader(dataDirectory: null);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => loader.SearchAsync(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetVersionsAsync_BlankPackageId_Throws(string packageId)
    {
        var loader = CreateLoader(dataDirectory: null);

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.GetVersionsAsync(packageId));
    }

    [Theory]
    [InlineData("", "1.0.0")]
    [InlineData("   ", "1.0.0")]
    [InlineData("Some.Plugin", "")]
    [InlineData("Some.Plugin", "   ")]
    public async Task LoadAsync_BlankArguments_Throw(string packageId, string version)
    {
        var loader = CreateLoader(dataDirectory: null);

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.LoadAsync(packageId, version));
    }

    [Fact]
    public async Task LoadAsync_RegistersKernelFunctionsInKernel()
    {
        var plugin = new KernelFunctionPlugin("tests.weather");
        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(plugin),
            kernel: kernel);

        var state = await loader.LoadAsync("Tests.Weather", "1.0.0");

        Assert.Equal("tests_weather", state.PluginName);
        Assert.Equal(["CurrentWeather"], state.FunctionNames);
        Assert.Equal(["tests_weather"], kernel.RegisteredPlugins);
    }

    [Fact]
    public async Task LoadAsync_ExposesLoadedFunctionsInTheToolCatalog()
    {
        var plugin = new KernelFunctionPlugin("tests.weather");
        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(plugin),
            kernel: kernel);

        await loader.LoadAsync("Tests.Weather", "1.0.0");

        var tool = Assert.Single(kernel.RegisteredTools);
        Assert.Equal("tests_weather.CurrentWeather", tool.FunctionName);
        Assert.Equal("tests_weather", tool.PluginName);
        Assert.Equal("Returns the current weather for a city.", tool.Description);
    }

    [Fact]
    public async Task LoadAsync_FillsLoadedPluginsAndRaisesChanged()
    {
        var plugin = new KernelFunctionPlugin("tests.weather");

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(plugin));

        var raised = 0;
        loader.LoadedPluginsChanged += (_, _) => raised++;

        var state = await loader.LoadAsync("Tests.Weather", "1.0.0");

        Assert.Single(loader.LoadedPlugins);
        Assert.Same(state, loader.LoadedPlugins[0]);
        Assert.Equal("Tests.Weather", state.PackageId);
        Assert.Equal("1.0.0", state.Version);
        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task LoadAsync_UsesInstalledPackageForState()
    {
        var plugin = new KernelFunctionPlugin("tests.weather");
        var packageManager = new FakePackageManager([typeof(DynamicPluginLoaderTests).Assembly.Location]);

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(plugin),
            packageManager: packageManager);

        var state = await loader.LoadAsync("Tests.Weather", "1.0.0");

        Assert.Equal(packageManager.GetInstallDirectory("Tests.Weather", "1.0.0"), state.InstallDirectory);
        Assert.Equal(1, packageManager.InstallCount);
    }

    [Fact]
    public async Task LoadAsync_Twice_ThrowsWithoutInstallingAgain()
    {
        var plugin = new KernelFunctionPlugin("tests.weather");
        var packageManager = new FakePackageManager([typeof(DynamicPluginLoaderTests).Assembly.Location]);

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(plugin),
            packageManager: packageManager);

        await loader.LoadAsync("Tests.Weather", "1.0.0");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => loader.LoadAsync("Tests.Weather", "1.0.0"));

        Assert.Equal(1, packageManager.InstallCount);
        Assert.Single(loader.LoadedPlugins);
    }

    [Fact]
    public async Task LoadAsync_TwoPluginsWithSameId_GetUniqueKernelNames()
    {
        var composition = new FakeCompositionService(
            new KernelFunctionPlugin("tests.weather"),
            new KernelFunctionPlugin("tests.weather"));

        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: composition,
            kernel: kernel);

        await loader.LoadAsync("Tests.Weather", "1.0.0");

        Assert.Equal(["tests_weather", "tests_weather_2"], kernel.RegisteredPlugins);
    }

    [Fact]
    public async Task LoadAsync_PluginWithoutKernelFunction_ThrowsAndReleasesComposition()
    {
        var composition = new FakeCompositionService(new FunctionlessPlugin("tests.agent-only"));

        await using var loader = CreateLoader(dataDirectory: null, composition: composition);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => loader.LoadAsync("Tests.Functionless", "1.0.0"));

        Assert.Contains("no [KernelFunction]", exception.Message, StringComparison.Ordinal);
        Assert.True(composition.LastComposition!.IsUnloaded);
        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task LoadAsync_PluginWithNullAgentFunctions_IsSkipped()
    {
        var composition = new FakeCompositionService(
            new NullFunctionsPlugin("tests.null-functions"),
            new KernelFunctionPlugin("tests.weather"));

        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: composition,
            kernel: kernel);

        var state = await loader.LoadAsync("Tests.Mixed", "1.0.0");

        Assert.Equal(["tests_weather"], kernel.RegisteredPlugins);
        Assert.Equal("tests_weather", state.PluginName);
    }

    [Fact]
    public async Task LoadAsync_RealComposition_RegistersExportedKernelFunctions()
    {
        var packageManager = new FakePackageManager(
            [typeof(AgentOnlyCompositionPlugin).Assembly.Location],
            AppContext.BaseDirectory);

        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new PluginCompositionService(),
            packageManager: packageManager,
            kernel: kernel);

        var state = await loader.LoadAsync("Tests.Composition", "1.0.0");

        Assert.Equal(["tests_agent_only"], kernel.RegisteredPlugins);
        Assert.Equal(["Echo"], state.FunctionNames);
    }

    [Fact]
    public async Task UnloadAsync_DisposesCompositionAndDeregistersFunctions()
    {
        var composition = new FakeCompositionService(new KernelFunctionPlugin("tests.weather"));
        var kernel = new SemanticKernelService(new FakeSettingsService(null));

        var loader = CreateLoader(dataDirectory: null, composition: composition, kernel: kernel);

        await loader.LoadAsync("Tests.Weather", "1.0.0");
        var unloaded = await loader.UnloadAsync("Tests.Weather");

        Assert.True(unloaded);
        Assert.True(composition.LastComposition!.IsUnloaded);
        Assert.Empty(kernel.RegisteredPlugins);
        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task UnloadAsync_RemovesNavigationPagesOfThePackage()
    {
        var composition = new FakeCompositionService(
            new KernelFunctionPlugin("tests.weather"),
            new UiContributor("tests.ui", "weather"));

        var registry = new PluginUiRegistry();
        var loader = CreateLoader(dataDirectory: null, composition: composition, uiRegistry: registry);

        await loader.LoadAsync("Tests.Weather", "1.0.0");
        Assert.NotEmpty(registry.Pages);

        await loader.UnloadAsync("Tests.Weather");

        Assert.Empty(registry.Pages);
    }

    [Fact]
    public async Task UnloadAsync_RaisesLoadedPluginsChanged()
    {
        var loader = CreateLoader(dataDirectory: null);
        var raised = 0;

        loader.LoadedPluginsChanged += (_, _) => raised++;

        await loader.LoadAsync("Tests.Weather", "1.0.0");
        Assert.Equal(1, raised);

        await loader.UnloadAsync("Tests.Weather");
        Assert.Equal(2, raised);
    }

    [Fact]
    public async Task UnloadAsync_Twice_ReportsNotLoadedTheSecondTime()
    {
        var loader = CreateLoader(dataDirectory: null);

        await loader.LoadAsync("Tests.Weather", "1.0.0");

        Assert.True(await loader.UnloadAsync("Tests.Weather"));
        Assert.False(await loader.UnloadAsync("Tests.Weather"));
    }

    [Fact]
    public async Task LoadAsync_AfterUnload_RegistersFunctionsAgain()
    {
        var composition = new FakeCompositionService(new KernelFunctionPlugin("tests.weather"));
        var kernel = new SemanticKernelService(new FakeSettingsService(null));
        var packageManager = new FakePackageManager([typeof(DynamicPluginLoaderTests).Assembly.Location]);

        var loader = CreateLoader(
            dataDirectory: null,
            composition: composition,
            packageManager: packageManager,
            kernel: kernel);

        await loader.LoadAsync("Tests.Weather", "1.0.0");
        await loader.UnloadAsync("Tests.Weather");

        var state = await loader.LoadAsync("Tests.Weather", "1.0.0");

        Assert.Equal(["tests_weather"], kernel.RegisteredPlugins);
        Assert.Equal("tests_weather", state.PluginName);
        Assert.Single(loader.LoadedPlugins);
    }

    [Fact]
    public async Task UnloadAsync_KeepsFilesOnDisk()
    {
        var packageManager = new FakePackageManager([typeof(DynamicPluginLoaderTests).Assembly.Location]);
        var loader = CreateLoader(dataDirectory: null, packageManager: packageManager);

        await loader.LoadAsync("Tests.Weather", "1.0.0");
        await loader.UnloadAsync("Tests.Weather");

        // Unloading is the "disable" path: nothing may be deleted.
        Assert.Empty(packageManager.UninstalledVersions);
    }

    [Fact]
    public async Task UninstallAsync_RemovesEveryInstalledVersion()
    {
        var packageManager = new FakePackageManager(
            [typeof(DynamicPluginLoaderTests).Assembly.Location],
            installedPackages:
            [
                new InstalledPluginPackage { PackageId = "Tests.Weather", Version = "1.0.0" },
                new InstalledPluginPackage { PackageId = "Tests.Weather", Version = "2.0.0" },
                new InstalledPluginPackage { PackageId = "Tests.Other", Version = "1.5.0" },
            ]);

        var loader = CreateLoader(dataDirectory: null, packageManager: packageManager);

        var removed = await loader.UninstallAsync("Tests.Weather");

        Assert.True(removed);
        Assert.Equal(
            [("Tests.Weather", "1.0.0"), ("Tests.Weather", "2.0.0")],
            packageManager.UninstalledVersions);
    }

    [Fact]
    public async Task UninstallAsync_UnloadsLoadedPackageFirst()
    {
        var composition = new FakeCompositionService(new KernelFunctionPlugin("tests.weather"));
        var kernel = new SemanticKernelService(new FakeSettingsService(null));
        var packageManager = new FakePackageManager(
            [typeof(DynamicPluginLoaderTests).Assembly.Location],
            installedPackages: [new InstalledPluginPackage { PackageId = "Tests.Weather", Version = "1.0.0" }]);

        var loader = CreateLoader(
            dataDirectory: null,
            composition: composition,
            packageManager: packageManager,
            kernel: kernel);

        await loader.LoadAsync("Tests.Weather", "1.0.0");

        Assert.True(await loader.UninstallAsync("Tests.Weather"));
        Assert.True(composition.LastComposition!.IsUnloaded);
        Assert.Empty(kernel.RegisteredPlugins);
        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task DisposeAsync_ReleasesLoadedCompositions()
    {
        var composition = new FakeCompositionService(new KernelFunctionPlugin("tests.weather"));

        var loader = CreateLoader(dataDirectory: null, composition: composition);

        await loader.LoadAsync("Tests.Weather", "1.0.0");
        await loader.DisposeAsync();

        Assert.True(composition.LastComposition!.IsUnloaded);
        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task UnloadAsync_ReportsNothingLoaded()
    {
        var loader = CreateLoader(dataDirectory: null);

        Assert.False(await loader.UnloadAsync("Some.Plugin"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UnloadAsync_BlankPackageId_Throws(string packageId)
    {
        var loader = CreateLoader(dataDirectory: null);

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.UnloadAsync(packageId));
    }

    [Fact]
    public async Task UninstallAsync_ReportsNothingInstalled()
    {
        var loader = CreateLoader(dataDirectory: null);

        Assert.False(await loader.UninstallAsync("Some.Plugin"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UninstallAsync_BlankPackageId_Throws(string packageId)
    {
        var loader = CreateLoader(dataDirectory: null);

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.UninstallAsync(packageId));
    }

    [Fact]
    public async Task DisposeAsync_Completes()
    {
        var loader = CreateLoader(dataDirectory: null);

        await loader.DisposeAsync();
    }

    [Fact]
    public async Task LoadAsync_UnapprovedPermissions_ThrowsAndReleasesComposition()
    {
        var composition = new FakeCompositionService(new NetworkPlugin("tests.network"));
        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: composition,
            kernel: kernel);

        var exception = await Assert.ThrowsAsync<PluginPermissionDeniedException>(
            () => loader.LoadAsync("Tests.Network", "1.0.0"));

        Assert.Equal("Tests.Network", exception.PackageId);
        Assert.Equal(PluginPermission.Network, exception.Required);
        Assert.Equal(PluginPermission.None, exception.Granted);
        Assert.Equal(PluginPermission.Network, exception.Missing);
        Assert.True(composition.LastComposition!.IsUnloaded);
        Assert.Empty(kernel.RegisteredPlugins);
        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task LoadAsync_ApprovedPermissions_RegistersPluginAndReportsThem()
    {
        var permissions = new PluginPermissionService(new FakeSettingsService(dataDirectory: null));

        // Approved under a different casing: NuGet ids are case-insensitive, so this must count.
        permissions.Grant("tests.network", PluginPermission.Network);

        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(new NetworkPlugin("tests.network")),
            kernel: kernel,
            permissions: permissions);

        var state = await loader.LoadAsync("Tests.Network", "1.0.0");

        Assert.Equal(PluginPermission.Network, state.Permissions);
        Assert.Equal(["tests_network"], kernel.RegisteredPlugins);
    }

    [Fact]
    public async Task LoadAsync_PartiallyApprovedPermissions_ReportsMissingCapabilities()
    {
        var permissions = new PluginPermissionService(new FakeSettingsService(dataDirectory: null));
        permissions.Grant("tests.network", PluginPermission.FileSystem);

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(new NetworkPlugin("tests.network")),
            permissions: permissions);

        var exception = await Assert.ThrowsAsync<PluginPermissionDeniedException>(
            () => loader.LoadAsync("Tests.Network", "1.0.0"));

        Assert.Equal(PluginPermission.FileSystem, exception.Granted);
        Assert.Equal(PluginPermission.Network, exception.Missing);
    }

    [Fact]
    public async Task LoadAsync_PluginDeclaringNothing_NeedsNoApproval()
    {
        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(new KernelFunctionPlugin("tests.weather")));

        var state = await loader.LoadAsync("Tests.Weather", "1.0.0");

        Assert.Equal(PluginPermission.None, state.Permissions);
    }

    [Fact]
    public async Task LoadAsync_UnapprovedCustomPermission_ThrowsAndNamesTheId()
    {
        var composition = new FakeCompositionService(new CustomPermissionPlugin("tests.custom"));
        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: composition,
            kernel: kernel);

        var exception = await Assert.ThrowsAsync<PluginPermissionDeniedException>(
            () => loader.LoadAsync("Tests.Custom", "1.0.0"));

        Assert.Equal(PluginPermission.None, exception.Required);
        Assert.Equal(["tests.custom/alerts"], exception.MissingCustomPermissions);
        Assert.True(composition.LastComposition!.IsUnloaded);
        Assert.Empty(kernel.RegisteredPlugins);
        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task LoadAsync_ApprovedCustomPermission_ActivatesThePlugin()
    {
        var permissions = new PluginPermissionService(new FakeSettingsService(dataDirectory: null));
        permissions.SetGrantedCustom("tests.custom", ["tests.custom/alerts"]);

        var kernel = new SemanticKernelService(new FakeSettingsService(dataDirectory: null));

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(new CustomPermissionPlugin("tests.custom")),
            kernel: kernel,
            permissions: permissions);

        await loader.LoadAsync("Tests.Custom", "1.0.0");

        Assert.Single(kernel.RegisteredPlugins);
    }

    [Fact]
    public async Task LoadAsync_StaleCustomApproval_IsDroppedSilently()
    {
        var settings = new FakeSettingsService(dataDirectory: null);

        // A hand-edited settings file approved an id the installed version no longer declares.
        settings.Current.PluginCustomPermissions["tests.custom"] =
            ["tests.custom/alerts", "tests.custom/gone"];

        var permissions = new PluginPermissionService(settings);

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(new CustomPermissionPlugin("tests.custom")),
            permissions: permissions,
            settings: settings);

        await loader.LoadAsync("Tests.Custom", "1.0.0");

        Assert.Equal(["tests.custom/alerts"], permissions.GetGrantedCustom("Tests.Custom"));
        Assert.Equal(["tests.custom/alerts"], settings.Current.PluginCustomPermissions["tests.custom"]);
    }

    [Fact]
    public async Task GetDeclarationAsync_ReturnsFixedAndCustomCapabilities()
    {
        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(new CustomPermissionPlugin("tests.custom")));

        var declaration = await loader.GetDeclarationAsync("Tests.Custom", "1.0.0");

        Assert.Equal(PluginPermission.None, declaration.Capabilities);
        Assert.Equal("tests.custom/alerts", Assert.Single(declaration.CustomPermissions).Id);
    }

    [Fact]
    public async Task LoadAsync_DeclarationThatThrows_RequiresEveryCapability()
    {
        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: new FakeCompositionService(new ThrowingPermissionPlugin("tests.broken")));

        var exception = await Assert.ThrowsAsync<PluginPermissionDeniedException>(
            () => loader.LoadAsync("Tests.Broken", "1.0.0"));

        // Failing safe: an unreadable declaration must not slip through with fewer rights.
        Assert.Equal(PluginPermission.All, exception.Required);
    }

    [Fact]
    public async Task GetRequiredPermissionsAsync_ComposesReadsAndReleases()
    {
        var composition = new FakeCompositionService(new NetworkPlugin("tests.network"));
        var packageManager = new FakePackageManager([typeof(DynamicPluginLoaderTests).Assembly.Location]);

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: composition,
            packageManager: packageManager);

        var required = await loader.GetRequiredPermissionsAsync("Tests.Network", "1.0.0");

        Assert.Equal(PluginPermission.Network, required);
        Assert.Equal(1, packageManager.InstallCount);
        Assert.True(composition.LastComposition!.IsUnloaded);
        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task GetRequiredPermissionsAsync_LoadedPackage_ReportsActiveComposition()
    {
        var composition = new FakeCompositionService(new KernelFunctionPlugin("tests.weather"));
        var packageManager = new FakePackageManager([typeof(DynamicPluginLoaderTests).Assembly.Location]);

        await using var loader = CreateLoader(
            dataDirectory: null,
            composition: composition,
            packageManager: packageManager);

        await loader.LoadAsync("Tests.Weather", "1.0.0");

        var required = await loader.GetRequiredPermissionsAsync("Tests.Weather", "1.0.0");

        Assert.Equal(PluginPermission.None, required);
        Assert.Equal(1, packageManager.InstallCount);
        Assert.False(composition.LastComposition!.IsUnloaded);
    }

    [Theory]
    [InlineData("", "1.0.0")]
    [InlineData("   ", "1.0.0")]
    [InlineData("Some.Plugin", "")]
    [InlineData("Some.Plugin", "   ")]
    public async Task GetRequiredPermissionsAsync_BlankArguments_Throw(string packageId, string version)
    {
        await using var loader = CreateLoader(dataDirectory: null);

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.GetRequiredPermissionsAsync(packageId, version));
    }

    private static DynamicPluginLoader CreateLoader(
        string? dataDirectory,
        IPluginCompositionService? composition = null,
        IPluginPackageManager? packageManager = null,
        ISemanticKernelService? kernel = null,
        IPluginUiRegistry? uiRegistry = null,
        IPluginPermissionService? permissions = null,
        FakeSettingsService? settings = null) =>
        new(
            settings ?? new FakeSettingsService(dataDirectory),
            packageManager ?? new FakePackageManager([typeof(DynamicPluginLoaderTests).Assembly.Location]),
            composition ?? new FakeCompositionService(new KernelFunctionPlugin("tests.sample")),
            permissions ?? new PluginPermissionService(new FakeSettingsService(dataDirectory)),
            kernel ?? new SemanticKernelService(new FakeSettingsService(dataDirectory)),
            uiRegistry ?? new PluginUiRegistry(),
            NullLogger<DynamicPluginLoader>.Instance);

    private sealed class FakeSettingsService(string? dataDirectory) : IAppSettingsService
    {
        public AppSettings Current { get; } = new() { DataDirectory = dataDirectory };

        public string SettingsPath => Path.Combine(Path.GetTempPath(), "appsettings.user.json");

        public void Load()
        {
        }

        public void Save()
        {
        }
    }
}

/// <summary>Package manager that reports a single package without touching the feed.</summary>
/// <param name="assemblyPaths">Assemblies the package reports as its content.</param>
/// <param name="installDirectory">
/// Optional install directory override; the real composition service needs one that exists.
/// </param>
internal sealed class FakePackageManager(
    IReadOnlyList<string> assemblyPaths,
    string? installDirectory = null,
    IReadOnlyList<InstalledPluginPackage>? installedPackages = null) : IPluginPackageManager
{
    public int InstallCount { get; private set; }

    /// <summary>Package versions the loader asked to delete, in call order.</summary>
    public List<(string PackageId, string Version)> UninstalledVersions { get; } = [];

    public string PluginsDirectory => Path.Combine(Path.GetTempPath(), "aaw-plugins");

    public string GetInstallDirectory(string packageId, string version) =>
        installDirectory ?? Path.Combine(PluginsDirectory, packageId, version);

    public bool IsInstalled(string packageId, string version) => false;

    public IReadOnlyList<InstalledPluginPackage> GetInstalledPackages() => installedPackages ?? [];

    public Task<InstalledPluginPackage> InstallAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        InstallCount++;

        return Task.FromResult(new InstalledPluginPackage
        {
            PackageId = packageId,
            Version = version,
            InstallDirectory = GetInstallDirectory(packageId, version),
            AssemblyPaths = assemblyPaths,
        });
    }

    public Task<bool> UninstallAsync(
        string packageId,
        string version,
        CancellationToken cancellationToken = default)
    {
        UninstalledVersions.Add((packageId, version));

        return Task.FromResult(true);
    }
}

/// <summary>Composition service that hands out a pre-built contributor list.</summary>
/// <remarks>
/// Skips MEF entirely so the loader can be exercised with plugin shapes no compiled assembly can
/// express, for example contributors without kernel functions or two contributors sharing an id.
/// </remarks>
internal sealed class FakeCompositionService(params IAgentWorkspacePlugin[] plugins) : IPluginCompositionService
{
    public ComposedPlugin? LastComposition { get; private set; }

    public ComposedPlugin Compose(InstalledPluginPackage package)
    {
        ArgumentNullException.ThrowIfNull(package);

        var composition = new ComposedPlugin(
            package.PackageId,
            package.Version,
            package.InstallDirectory,
            package.AssemblyPaths,
            plugins,
            new CompositionContainer(),
            new PluginLoadContext(package.InstallDirectory));

        LastComposition = composition;

        return composition;
    }
}

/// <summary>UI contributor that adds a single navigation page.</summary>
public sealed class UiContributor(string id, string navigationKey) : IUiPlugin
{
    public string Id => id;

    public string Name => id;

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public IReadOnlyList<PluginViewContribution> Views { get; } =
        [new PluginViewContribution(navigationKey, typeof(object))];
}

/// <summary>Agent contributor that exposes one kernel function.</summary>
public sealed class KernelFunctionPlugin(string id) : IAgentPlugin
{
    public string Id => id;

    public string Name => id;

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public object AgentFunctions => this;

    [KernelFunction]
    [Description("Returns the current weather for a city.")]
    public string CurrentWeather(string city) => city;
}

/// <summary>Agent contributor whose object exposes no kernel function.</summary>
public sealed class FunctionlessPlugin(string id) : IAgentPlugin
{
    public string Id => id;

    public string Name => id;

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public object AgentFunctions => this;

    public string Describe() => id;
}

/// <summary>Agent contributor that does not provide a functions object at all.</summary>
public sealed class NullFunctionsPlugin(string id) : IAgentPlugin
{
    public string Id => id;

    public string Name => id;

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public object AgentFunctions => null!;
}

/// <summary>Agent contributor that declares network access.</summary>
public sealed class NetworkPlugin(string id) : IAgentPlugin, IPluginPermissions
{
    public string Id => id;

    public string Name => id;

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public PluginPermission Permissions => PluginPermission.Network;

    public object AgentFunctions => this;

    [KernelFunction]
    [Description("Downloads the resource at the given address.")]
    public string Download(string address) => address;
}

/// <summary>Agent contributor whose permission declaration cannot be read.</summary>
public sealed class ThrowingPermissionPlugin(string id) : IAgentPlugin, IPluginPermissions
{
    public string Id => id;

    public string Name => id;

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public PluginPermission Permissions =>
        throw new InvalidOperationException("The declaration is unreadable.");

    public object AgentFunctions => this;

    [KernelFunction]
    [Description("Returns the given value.")]
    public string Echo(string value) => value;
}

/// <summary>Agent contributor that declares its own (custom) capabilities.</summary>
/// <param name="id">Id of the contributor, which owns the custom namespace.</param>
public sealed class CustomPermissionPlugin(string id) : IAgentPlugin, IPluginCustomPermissions
{
    public string Id => id;

    public string Name => id;

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public IReadOnlyList<PluginCustomPermission> CustomPermissions { get; } =
    [
        new(id + "/alerts", "Alerts", "Raises alerts.", true),
    ];

    public object AgentFunctions => this;

    [KernelFunction]
    [Description("Returns the given value.")]
    public string Echo(string value) => value;
}
