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

    private static DynamicPluginLoader CreateLoader(
        string? dataDirectory,
        IPluginCompositionService? composition = null,
        IPluginPackageManager? packageManager = null,
        ISemanticKernelService? kernel = null,
        IPluginUiRegistry? uiRegistry = null) =>
        new(
            new FakeSettingsService(dataDirectory),
            packageManager ?? new FakePackageManager([typeof(DynamicPluginLoaderTests).Assembly.Location]),
            composition ?? new FakeCompositionService(new KernelFunctionPlugin("tests.sample")),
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
    string? installDirectory = null) : IPluginPackageManager
{
    public int InstallCount { get; private set; }

    public string PluginsDirectory => Path.Combine(Path.GetTempPath(), "aaw-plugins");

    public string GetInstallDirectory(string packageId, string version) =>
        installDirectory ?? Path.Combine(PluginsDirectory, packageId, version);

    public bool IsInstalled(string packageId, string version) => false;

    public IReadOnlyList<InstalledPluginPackage> GetInstalledPackages() => [];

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
        CancellationToken cancellationToken = default) => Task.FromResult(false);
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
