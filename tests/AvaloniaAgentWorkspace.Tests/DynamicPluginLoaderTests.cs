using System;
using System.IO;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Marketplace;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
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
    public async Task LoadAsync_ValidArguments_ThrowsNotSupported()
    {
        var loader = CreateLoader(dataDirectory: null);

        await Assert.ThrowsAsync<NotSupportedException>(
            () => loader.LoadAsync("Some.Plugin", "1.0.0"));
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

    private static DynamicPluginLoader CreateLoader(string? dataDirectory) =>
        new(
            new FakeSettingsService(dataDirectory),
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
