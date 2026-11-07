using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Runtime.Loader;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Composition;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class PluginCompositionTests
{
    [Theory]
    [InlineData("AvaloniaAgentWorkspace.Core")]
    [InlineData("Avalonia.Base")]
    [InlineData("PleasantUI")]
    [InlineData("PleasantUI.ToolKit")]
    [InlineData("System.ComponentModel.Composition")]
    [InlineData("Microsoft.SemanticKernel.Abstractions")]
    [InlineData("Microsoft.Extensions.Logging.Abstractions")]
    [InlineData("ModelContextProtocol")]
    public void IsShared_HostAssembly_IsShared(string assemblyName)
    {
        Assert.True(HostSharedAssemblies.IsShared(assemblyName));
    }

    [Theory]
    [InlineData("Newtonsoft.Json")]
    [InlineData("MyCompany.Contoso.Plugin")]
    [InlineData("Contoso.Plugin")]
    [InlineData("Hummingbird")]
    public void IsShared_ThirdPartyAssembly_IsNotShared(string assemblyName)
    {
        Assert.False(HostSharedAssemblies.IsShared(assemblyName));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsShared_BlankName_IsNotShared(string? assemblyName)
    {
        Assert.False(HostSharedAssemblies.IsShared(assemblyName));
    }

    [Fact]
    public void Compose_NullPackage_Throws()
    {
        var service = new PluginCompositionService();

        Assert.Throws<ArgumentNullException>(() => service.Compose(null!));
    }

    [Fact]
    public void Compose_MissingInstallDirectory_Throws()
    {
        var service = new PluginCompositionService();
        var package = CreatePackage(Path.Combine(Path.GetTempPath(), $"aaw-missing-{Guid.NewGuid():N}"));

        Assert.Throws<DirectoryNotFoundException>(() => service.Compose(package));
    }

    [Fact]
    public void Compose_WithoutAssemblyPaths_Throws()
    {
        var service = new PluginCompositionService();
        var directory = CreateTempDirectory();

        try
        {
            var package = CreatePackage(directory);

            Assert.Throws<InvalidOperationException>(() => service.Compose(package));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Compose_WithNonManagedAssembly_Throws()
    {
        var service = new PluginCompositionService();
        var directory = CreateTempDirectory();

        try
        {
            // A .nupkg may carry native binaries; composing them must fail cleanly, not crash.
            var path = Path.Combine(directory, "native.dll");
            File.WriteAllText(path, "not a managed assembly");
            var package = CreatePackage(directory, path);

            Assert.Throws<InvalidOperationException>(() => service.Compose(package));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Compose_AssemblyWithoutPluginExports_Throws()
    {
        var service = new PluginCompositionService();
        var package = CreatePackage(
            AppContext.BaseDirectory,
            typeof(IAppSettingsService).Assembly.Location);

        Assert.Throws<InvalidOperationException>(() => service.Compose(package));
    }

    [Fact]
    public void Compose_LoadsPluginsIntoSeparateCollectibleContext()
    {
        var service = new PluginCompositionService();

        using var composition = service.Compose(CreateTestPackage());

        Assert.NotSame(AssemblyLoadContext.Default, composition.LoadContext);
        Assert.True(composition.LoadContext.IsCollectible);

        var plugin = composition.Plugins[0];

        // Same type name, different assembly instance: the plugin really lives in its own context.
        Assert.NotSame(typeof(CompositionSamplePlugin).Assembly, plugin.GetType().Assembly);
        Assert.Same(composition.LoadContext, AssemblyLoadContext.GetLoadContext(plugin.GetType().Assembly));
    }

    [Fact]
    public void Compose_CarriesPackageMetadata()
    {
        var service = new PluginCompositionService();
        var package = CreateTestPackage();

        using var composition = service.Compose(package);

        Assert.Equal(package.PackageId, composition.PackageId);
        Assert.Equal(package.Version, composition.Version);
        Assert.Equal(package.InstallDirectory, composition.InstallDirectory);
        Assert.Single(composition.AssemblyPaths);
        Assert.False(composition.IsUnloaded);
    }

    [Fact]
    public void Compose_CollectsEveryContributor()
    {
        var service = new PluginCompositionService();

        using var composition = service.Compose(CreateTestPackage());

        // Three exported classes; the two-contract class is composed once, not twice.
        Assert.Equal(3, composition.Plugins.Count);
        Assert.Equal(
            ["tests.agent-only", "tests.dual-export", "tests.sample"],
            composition.Plugins.Select(plugin => plugin.Id).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Compose_SplitsAgentAndUiContributors()
    {
        var service = new PluginCompositionService();

        using var composition = service.Compose(CreateTestPackage());

        Assert.Equal(3, composition.AgentPlugins.Count);
        Assert.Equal(2, composition.UiPlugins.Count);
    }

    [Fact]
    public void Compose_ThenDisposeTwice_UnloadsOnce()
    {
        var service = new PluginCompositionService();
        var composition = service.Compose(CreateTestPackage());

        composition.Dispose();
        composition.Dispose();

        Assert.True(composition.IsUnloaded);
    }

    private static InstalledPluginPackage CreateTestPackage() =>
        CreatePackage(AppContext.BaseDirectory, typeof(CompositionSamplePlugin).Assembly.Location);

    private static InstalledPluginPackage CreatePackage(string installDirectory, params string[] assemblyPaths) =>
        new()
        {
            PackageId = "tests.sample",
            Version = "1.0.0",
            InstallDirectory = installDirectory,
            AssemblyPaths = assemblyPaths,
        };

    private static string CreateTempDirectory()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"aaw-compose-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);

        return directory;
    }
}

/// <summary>Plugin that exports the base contract and provides both capabilities.</summary>
[Export(typeof(IAgentWorkspacePlugin))]
public sealed class CompositionSamplePlugin : IAgentPlugin, IUiPlugin
{
    public string Id => "tests.sample";

    public string Name => "Sample Plugin";

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => "Plugin composed by the composition tests.";

    public object AgentFunctions => this;

    public IReadOnlyList<PluginViewContribution> Views => [];
}

/// <summary>Plugin that exports only the agent contract and contributes kernel functions.</summary>
[Export(typeof(IAgentPlugin))]
public sealed class AgentOnlyCompositionPlugin : IAgentPlugin
{
    public string Id => "tests.agent-only";

    public string Name => "Agent Only Plugin";

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public object AgentFunctions => this;

    /// <summary>Minimal kernel function; the function-echo keeps the call observable.</summary>
    [KernelFunction]
    [Description("Returns the given text unchanged.")]
    public string Echo(string text) => text;
}

/// <summary>Plugin that exports two contracts, so MEF would instantiate it twice.</summary>
[Export(typeof(IAgentPlugin))]
[Export(typeof(IUiPlugin))]
public sealed class DualExportCompositionPlugin : IAgentPlugin, IUiPlugin
{
    public string Id => "tests.dual-export";

    public string Name => "Dual Export Plugin";

    public string? Version => "1.0.0";

    public string? Author => "Tests";

    public string? Description => null;

    public object AgentFunctions => this;

    public IReadOnlyList<PluginViewContribution> Views => [];
}
