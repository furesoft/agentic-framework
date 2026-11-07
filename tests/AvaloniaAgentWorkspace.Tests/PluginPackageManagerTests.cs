using System;
using System.IO;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Marketplace;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class PluginPackageManagerTests : IDisposable
{
    private readonly string _dataDirectory =
        Path.Combine(Path.GetTempPath(), $"aaw-plugin-tests-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_dataDirectory))
        {
            Directory.Delete(_dataDirectory, recursive: true);
        }
    }

    [Fact]
    public void PluginsDirectory_UsesConfiguredDataDirectory()
    {
        var manager = CreateManager(_dataDirectory);

        Assert.Equal(
            Path.Combine(_dataDirectory, PluginPackageManager.PluginsFolderName),
            manager.PluginsDirectory);
    }

    [Fact]
    public void GetInstallDirectory_BuildsVersionedPath()
    {
        var manager = CreateManager(_dataDirectory);

        var directory = manager.GetInstallDirectory("Example.Plugin", "1.2.3");

        Assert.Equal(
            Path.Combine(_dataDirectory, "plugins", "example.plugin", "1.2.3"),
            directory);
    }

    [Fact]
    public void GetInstallDirectory_NormalisesCaseAndWhitespace()
    {
        var manager = CreateManager(_dataDirectory);

        var directory = manager.GetInstallDirectory("  Example.Plugin  ", "  1.0.0-Beta  ");

        Assert.Equal(
            Path.Combine(_dataDirectory, "plugins", "example.plugin", "1.0.0-beta"),
            directory);
    }

    [Fact]
    public void GetInstallDirectory_DoesNotTouchFileSystem()
    {
        var manager = CreateManager(_dataDirectory);

        manager.GetInstallDirectory("Example.Plugin", "1.0.0");

        Assert.False(Directory.Exists(manager.PluginsDirectory));
    }

    [Theory]
    [InlineData(null, "1.0.0")]
    [InlineData("", "1.0.0")]
    [InlineData("   ", "1.0.0")]
    [InlineData("Example.Plugin", null)]
    [InlineData("Example.Plugin", "")]
    [InlineData("Example.Plugin", "   ")]
    public void GetInstallDirectory_BlankArguments_Throw(string? packageId, string? version)
    {
        var manager = CreateManager(_dataDirectory);

        Assert.ThrowsAny<ArgumentException>(
            () => manager.GetInstallDirectory(packageId!, version!));
    }

    [Theory]
    [InlineData("../evil")]
    [InlineData("..\\evil")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("a:b")]
    public void GetInstallDirectory_TraversalAttempt_Throws(string packageId)
    {
        var manager = CreateManager(_dataDirectory);

        Assert.Throws<ArgumentException>(
            () => manager.GetInstallDirectory(packageId, "1.0.0"));
    }

    [Fact]
    public void IsInstalled_WithoutFiles_ReturnsFalse()
    {
        var manager = CreateManager(_dataDirectory);

        Assert.False(manager.IsInstalled("Example.Plugin", "1.0.0"));
    }

    [Fact]
    public void IsInstalled_WithAssembly_ReturnsTrue()
    {
        var manager = CreateManager(_dataDirectory);
        CreateInstalledPackage(_dataDirectory, "example.plugin", "1.0.0");

        Assert.True(manager.IsInstalled("Example.Plugin", "1.0.0"));
    }

    [Fact]
    public void IsInstalled_DirectoryWithoutAssembly_ReturnsFalse()
    {
        var manager = CreateManager(_dataDirectory);
        Directory.CreateDirectory(
            Path.Combine(_dataDirectory, "plugins", "example.plugin", "1.0.0"));

        Assert.False(manager.IsInstalled("Example.Plugin", "1.0.0"));
    }

    [Fact]
    public void GetInstalledPackages_WithoutPluginsDirectory_ReturnsEmpty()
    {
        var manager = CreateManager(_dataDirectory);

        Assert.Empty(manager.GetInstalledPackages());
    }

    [Fact]
    public void GetInstalledPackages_ListsEveryVersionWithAssemblies()
    {
        var manager = CreateManager(_dataDirectory);
        CreateInstalledPackage(_dataDirectory, "example.plugin", "1.0.0");
        CreateInstalledPackage(_dataDirectory, "example.plugin", "2.0.0");
        CreateInstalledPackage(_dataDirectory, "other.plugin", "0.1.0");

        var packages = manager.GetInstalledPackages();

        Assert.Equal(3, packages.Count);
        Assert.Contains(packages, package => package.PackageId == "example.plugin" && package.Version == "1.0.0");
        Assert.Contains(packages, package => package.PackageId == "example.plugin" && package.Version == "2.0.0");
        Assert.Contains(packages, package => package.PackageId == "other.plugin" && package.Version == "0.1.0");
        Assert.All(packages, package => Assert.Single(package.AssemblyPaths));
    }

    [Fact]
    public void GetInstalledPackages_SkipsVersionsWithoutAssemblies()
    {
        var manager = CreateManager(_dataDirectory);
        CreateInstalledPackage(_dataDirectory, "example.plugin", "1.0.0");
        Directory.CreateDirectory(
            Path.Combine(_dataDirectory, "plugins", "example.plugin", "9.9.9"));

        var packages = manager.GetInstalledPackages();

        Assert.Single(packages);
        Assert.Equal("1.0.0", packages[0].Version);
    }

    [Fact]
    public async Task InstallAsync_AlreadyInstalled_ReturnsWithoutDownloading()
    {
        var manager = CreateManager(_dataDirectory);
        CreateInstalledPackage(_dataDirectory, "example.plugin", "1.0.0");

        var result = await manager.InstallAsync("Example.Plugin", "1.0.0");

        Assert.Equal("example.plugin", result.PackageId);
        Assert.Equal("1.0.0", result.Version);
        Assert.Single(result.AssemblyPaths);
    }

    [Theory]
    [InlineData("not-a-version")]
    [InlineData("1.0.0.0.0")]
    [InlineData("1..0")]
    public async Task InstallAsync_InvalidVersion_Throws(string version)
    {
        var manager = CreateManager(_dataDirectory);

        await Assert.ThrowsAsync<ArgumentException>(
            () => manager.InstallAsync("Example.Plugin", version));
    }

    [Fact]
    public async Task UninstallAsync_MissingPackage_ReturnsFalse()
    {
        var manager = CreateManager(_dataDirectory);

        Assert.False(await manager.UninstallAsync("Example.Plugin", "1.0.0"));
    }

    [Fact]
    public async Task UninstallAsync_DeletesVersionAndEmptyPackageDirectory()
    {
        var manager = CreateManager(_dataDirectory);
        CreateInstalledPackage(_dataDirectory, "example.plugin", "1.0.0");

        Assert.True(await manager.UninstallAsync("Example.Plugin", "1.0.0"));
        Assert.False(Directory.Exists(Path.Combine(_dataDirectory, "plugins", "example.plugin")));
    }

    [Fact]
    public async Task UninstallAsync_KeepsPackageDirectoryWithOtherVersions()
    {
        var manager = CreateManager(_dataDirectory);
        CreateInstalledPackage(_dataDirectory, "example.plugin", "1.0.0");
        CreateInstalledPackage(_dataDirectory, "example.plugin", "2.0.0");

        Assert.True(await manager.UninstallAsync("Example.Plugin", "1.0.0"));

        var remaining = Assert.Single(manager.GetInstalledPackages());
        Assert.Equal("2.0.0", remaining.Version);
    }

    private static void CreateInstalledPackage(
        string dataDirectory,
        string packageFolder,
        string versionFolder)
    {
        var directory = Path.Combine(dataDirectory, "plugins", packageFolder, versionFolder);
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "plugin.dll"), "not a real assembly");
    }

    private static PluginPackageManager CreateManager(string dataDirectory) =>
        new(
            new FakeSettingsService(dataDirectory),
            NullLogger<PluginPackageManager>.Instance);

    private sealed class FakeSettingsService(string dataDirectory) : IAppSettingsService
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
