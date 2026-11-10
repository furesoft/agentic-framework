using System;
using System.IO;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Plugins.Security;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class PluginPermissionServiceTests
{
    [Fact]
    public void Constructor_NullSettings_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new PluginPermissionService(null!));
    }

    [Fact]
    public void GetGranted_UnknownPackage_ReturnsNone()
    {
        var service = CreateService(out _);

        Assert.Equal(PluginPermission.None, service.GetGranted("Some.Plugin"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetGranted_BlankPackageId_Throws(string packageId)
    {
        var service = CreateService(out _);

        Assert.Throws<ArgumentException>(() => service.GetGranted(packageId));
    }

    [Fact]
    public void Grant_StoresUnionOfCapabilitiesAndSaves()
    {
        var service = CreateService(out var settings);

        service.Grant("Some.Plugin", PluginPermission.FileSystem);
        service.Grant("Some.Plugin", PluginPermission.Network);

        Assert.Equal(
            PluginPermission.FileSystem | PluginPermission.Network,
            service.GetGranted("Some.Plugin"));
        Assert.Equal(2, settings.SaveCount);
        Assert.Equal("FileSystem, Network", settings.Current.PluginPermissions["some.plugin"]);
    }

    [Fact]
    public void Grant_LowerCasesThePackageId()
    {
        var service = CreateService(out var settings);

        service.Grant("  Some.Plugin  ", PluginPermission.System);

        Assert.Equal(PluginPermission.System, service.GetGranted("SOME.PLUGIN"));
        Assert.Equal(["some.plugin"], settings.Current.PluginPermissions.Keys);
    }

    [Fact]
    public void Grant_RepeatedEqualCapabilities_DoesNotSaveOrRaise()
    {
        var service = CreateService(out var settings);
        service.Grant("Some.Plugin", PluginPermission.FileSystem);

        var raised = 0;
        service.PermissionsChanged += (_, _) => raised++;

        service.Grant("Some.Plugin", PluginPermission.FileSystem);

        Assert.Equal(1, settings.SaveCount);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void Grant_EmptyCapabilities_DoesNotCreateEntry()
    {
        var service = CreateService(out var settings);

        service.Grant("Some.Plugin", PluginPermission.None);

        Assert.Empty(settings.Current.PluginPermissions);
        Assert.Equal(0, settings.SaveCount);
    }

    [Fact]
    public void Grant_RaisesPermissionsChanged()
    {
        var service = CreateService(out _);

        var raised = 0;
        service.PermissionsChanged += (_, _) => raised++;

        service.Grant("Some.Plugin", PluginPermission.Network);

        Assert.Equal(1, raised);
    }

    [Fact]
    public void IsGranted_RequiresEveryCapability()
    {
        var service = CreateService(out _);
        service.Grant("Some.Plugin", PluginPermission.FileSystem);

        Assert.True(service.IsGranted("Some.Plugin", PluginPermission.FileSystem));
        Assert.True(service.IsGranted("Some.Plugin", PluginPermission.None));
        Assert.False(service.IsGranted("Some.Plugin", PluginPermission.FileSystem | PluginPermission.Network));
    }

    [Fact]
    public void Revoke_RemovesApprovalAndSaves()
    {
        var service = CreateService(out var settings);
        service.Grant("Some.Plugin", PluginPermission.Network);

        var raised = 0;
        service.PermissionsChanged += (_, _) => raised++;

        Assert.True(service.Revoke("Some.Plugin"));

        Assert.Equal(PluginPermission.None, service.GetGranted("Some.Plugin"));
        Assert.Empty(settings.Current.PluginPermissions);
        Assert.Equal(2, settings.SaveCount);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Revoke_UnknownPackage_ReturnsFalseWithoutSaving()
    {
        var service = CreateService(out var settings);

        var raised = 0;
        service.PermissionsChanged += (_, _) => raised++;

        Assert.False(service.Revoke("Some.Plugin"));

        Assert.Equal(0, settings.SaveCount);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void GetGranted_UnreadableValue_ReturnsNone()
    {
        var service = CreateService(out var settings);
        settings.Current.PluginPermissions["some.plugin"] = "Everything";

        // A hand-edited settings file must never grant rights the enum does not define.
        Assert.Equal(PluginPermission.None, service.GetGranted("Some.Plugin"));
    }

    [Theory]
    [InlineData("FileSystem", PluginPermission.FileSystem)]
    [InlineData("fileSystem", PluginPermission.FileSystem)]
    [InlineData("FileSystem, Network", PluginPermission.FileSystem | PluginPermission.Network)]
    [InlineData(" All ", PluginPermission.All)]
    [InlineData("None", PluginPermission.None)]
    [InlineData("", PluginPermission.None)]
    [InlineData(null, PluginPermission.None)]
    [InlineData("7", PluginPermission.FileSystem | PluginPermission.Network | PluginPermission.System)]
    [InlineData("8", PluginPermission.Scheduling)]
    [InlineData(
        "15",
        PluginPermission.FileSystem | PluginPermission.Network | PluginPermission.System | PluginPermission.Scheduling)]
    [InlineData("16", PluginPermission.Clipboard)]
    [InlineData("32", PluginPermission.Screen)]
    [InlineData("64", PluginPermission.Processes)]
    [InlineData("128", PluginPermission.Input)]
    [InlineData("255", PluginPermission.All)]

    // 256 is not a defined flag, so a hand-edited file cannot grant it.
    [InlineData("256", PluginPermission.None)]
    public void Parse_AcceptsFlagStringsAndFallsBackToNone(string? value, PluginPermission expected)
    {
        Assert.Equal(expected, PluginPermissions.Parse(value));
    }

    [Fact]
    public void Format_RoundTripsThroughParse()
    {
        var formatted = PluginPermissions.Format(PluginPermission.FileSystem | PluginPermission.System);

        Assert.Equal("FileSystem, System", formatted);
        Assert.Equal(PluginPermission.FileSystem | PluginPermission.System, PluginPermissions.Parse(formatted));
    }

    [Fact]
    public void Split_ListsSetFlagsInDeclarationOrder()
    {
        Assert.Equal(
            [
                PluginPermission.FileSystem,
                PluginPermission.Network,
                PluginPermission.System,
                PluginPermission.Scheduling,
                PluginPermission.Clipboard,
                PluginPermission.Screen,
                PluginPermission.Processes,
                PluginPermission.Input,
            ],
            PluginPermissions.Split(PluginPermission.All));

        Assert.Empty(PluginPermissions.Split(PluginPermission.None));
    }

    [Fact]
    public void Covers_RequiresEveryBitOfTheRequirement()
    {
        Assert.True(PluginPermissions.Covers(PluginPermission.All, PluginPermission.Network));
        Assert.True(PluginPermissions.Covers(PluginPermission.None, PluginPermission.None));
        Assert.False(PluginPermissions.Covers(PluginPermission.FileSystem, PluginPermission.All));
    }

    private static PluginPermissionService CreateService(out RecordingSettingsService settings)
    {
        settings = new RecordingSettingsService();

        return new PluginPermissionService(settings);
    }

    /// <summary>Settings service that counts saves and never touches the disk.</summary>
    private sealed class RecordingSettingsService : IAppSettingsService
    {
        public AppSettings Current { get; } = new();

        public int SaveCount { get; private set; }

        public string SettingsPath => Path.Combine(Path.GetTempPath(), "appsettings.user.json");

        public void Load()
        {
        }

        public void Save() => SaveCount++;
    }
}
