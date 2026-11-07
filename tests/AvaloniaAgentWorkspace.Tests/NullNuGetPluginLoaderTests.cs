using System;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class NullNuGetPluginLoaderTests
{
    [Fact]
    public void PluginsDirectory_IsEmpty()
    {
        var loader = new NullNuGetPluginLoader();

        Assert.Equal(string.Empty, loader.PluginsDirectory);
    }

    [Fact]
    public void LoadedPlugins_IsEmpty()
    {
        var loader = new NullNuGetPluginLoader();

        Assert.Empty(loader.LoadedPlugins);
    }

    [Fact]
    public async Task SearchAsync_ReturnsNoResults()
    {
        var loader = new NullNuGetPluginLoader();

        var results = await loader.SearchAsync("semantic kernel");

        Assert.Empty(results);
    }

    [Theory]
    [InlineData(-1, 20)]
    [InlineData(0, -1)]
    public async Task SearchAsync_NegativePaging_Throws(int skip, int take)
    {
        var loader = new NullNuGetPluginLoader();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => loader.SearchAsync("semantic kernel", skip, take));
    }

    [Fact]
    public async Task GetVersionsAsync_ReturnsNoVersions()
    {
        var loader = new NullNuGetPluginLoader();

        var versions = await loader.GetVersionsAsync("Some.Package");

        Assert.Empty(versions);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetVersionsAsync_BlankPackageId_Throws(string packageId)
    {
        var loader = new NullNuGetPluginLoader();

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.GetVersionsAsync(packageId));
    }

    [Fact]
    public async Task LoadAsync_AlwaysThrows()
    {
        var loader = new NullNuGetPluginLoader();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => loader.LoadAsync("Some.Package", "1.0.0"));
    }

    [Theory]
    [InlineData("", "1.0.0")]
    [InlineData("   ", "1.0.0")]
    [InlineData("Some.Package", "")]
    [InlineData("Some.Package", "   ")]
    public async Task LoadAsync_BlankArguments_Throw(string packageId, string version)
    {
        var loader = new NullNuGetPluginLoader();

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.LoadAsync(packageId, version));
    }

    [Fact]
    public async Task UnloadAsync_ReportsNothingLoaded()
    {
        var loader = new NullNuGetPluginLoader();

        Assert.False(await loader.UnloadAsync("Some.Package"));
    }

    [Fact]
    public async Task GetRequiredPermissionsAsync_ReportsNone()
    {
        var loader = new NullNuGetPluginLoader();

        Assert.Equal(PluginPermission.None, await loader.GetRequiredPermissionsAsync("Some.Package", "1.0.0"));
    }

    [Theory]
    [InlineData("", "1.0.0")]
    [InlineData("   ", "1.0.0")]
    [InlineData("Some.Package", "")]
    [InlineData("Some.Package", "   ")]
    public async Task GetRequiredPermissionsAsync_BlankArguments_Throw(string packageId, string version)
    {
        var loader = new NullNuGetPluginLoader();

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.GetRequiredPermissionsAsync(packageId, version));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UnloadAsync_BlankPackageId_Throws(string packageId)
    {
        var loader = new NullNuGetPluginLoader();

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.UnloadAsync(packageId));
    }

    [Fact]
    public async Task UninstallAsync_ReportsNothingInstalled()
    {
        var loader = new NullNuGetPluginLoader();

        Assert.False(await loader.UninstallAsync("Some.Package"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UninstallAsync_BlankPackageId_Throws(string packageId)
    {
        var loader = new NullNuGetPluginLoader();

        await Assert.ThrowsAsync<ArgumentException>(
            () => loader.UninstallAsync(packageId));
    }

    [Fact]
    public async Task DisposeAsync_Completes()
    {
        var loader = new NullNuGetPluginLoader();

        await loader.DisposeAsync();
    }
}
