using System;
using System.IO;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the custom (package-declared) half of <see cref="PluginPermissionService"/>, including the
/// interaction with the fixed capability flags.
/// </summary>
public sealed class PluginPermissionServiceCustomTests
{
    [Fact]
    public void GetGrantedCustom_UnknownPackage_ReturnsEmpty()
    {
        var service = CreateService(out _);

        Assert.Empty(service.GetGrantedCustom("Some.Plugin"));
    }

    [Fact]
    public void SetGrantedCustom_PersistsNormalizedIdsAndSaves()
    {
        var service = CreateService(out var settings);

        service.SetGrantedCustom(
            "Some.Plugin",
            [" Some.Plugin/Alerts ", "some.plugin/notify", "  "]);

        Assert.Equal(
            ["some.plugin/alerts", "some.plugin/notify"],
            service.GetGrantedCustom("SOME.PLUGIN"));
        Assert.Equal(1, settings.SaveCount);
        Assert.Equal(
            ["some.plugin/alerts", "some.plugin/notify"],
            settings.Current.PluginCustomPermissions["some.plugin"]);
    }

    [Fact]
    public void SetGrantedCustom_RoundTripsThroughTheSettingsFile()
    {
        var settings = new RecordingSettingsService();

        var first = new PluginPermissionService(settings);
        first.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);

        // A second service over the same settings object sees the persisted ids: this is what a
        // restart does after AppSettings was loaded from disk.
        var second = new PluginPermissionService(settings);

        Assert.True(second.IsCustomGranted("Some.Plugin", ["some.plugin/alerts"]));
    }

    [Fact]
    public void IsCustomGranted_RequiresEveryId()
    {
        var service = CreateService(out _);
        service.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);

        Assert.True(service.IsCustomGranted("Some.Plugin", ["some.plugin/alerts"]));
        Assert.True(service.IsCustomGranted("Some.Plugin", []));
        Assert.False(service.IsCustomGranted(
            "Some.Plugin",
            ["some.plugin/alerts", "some.plugin/notify"]));
    }

    [Fact]
    public void IsCustomGranted_ComparesCaseInsensitively()
    {
        var service = CreateService(out _);
        service.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);

        Assert.True(service.IsCustomGranted("SOME.PLUGIN", ["SOME.PLUGIN/Alerts"]));
    }

    [Fact]
    public void SetGrantedCustom_EmptyList_RemovesTheEntry()
    {
        var service = CreateService(out var settings);
        service.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);

        service.SetGrantedCustom("Some.Plugin", []);

        Assert.Empty(service.GetGrantedCustom("Some.Plugin"));
        Assert.False(settings.Current.PluginCustomPermissions.ContainsKey("some.plugin"));
    }

    [Fact]
    public void SetGrantedCustom_RaisesPermissionsChanged()
    {
        var service = CreateService(out _);
        var raised = 0;
        service.PermissionsChanged += (_, _) => raised++;

        service.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);
        service.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);

        // The second call is a no-op and must not raise again.
        Assert.Equal(1, raised);
    }

    [Fact]
    public void SetGranted_WithdrawingFixedCapabilities_KeepsCustomGrants()
    {
        var service = CreateService(out _);
        service.SetGranted("Some.Plugin", PluginPermission.Network);
        service.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);

        service.SetGranted("Some.Plugin", PluginPermission.None);

        Assert.Equal(PluginPermission.None, service.GetGranted("Some.Plugin"));
        Assert.Equal(["some.plugin/alerts"], service.GetGrantedCustom("Some.Plugin"));
    }

    [Fact]
    public void Revoke_RemovesFixedAndCustomGrants()
    {
        var service = CreateService(out var settings);
        service.SetGranted("Some.Plugin", PluginPermission.Network);
        service.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);
        var savesBefore = settings.SaveCount;

        service.Revoke("Some.Plugin");

        Assert.Equal(PluginPermission.None, service.GetGranted("Some.Plugin"));
        Assert.Empty(service.GetGrantedCustom("Some.Plugin"));
        Assert.Equal(savesBefore + 1, settings.SaveCount);
    }

    [Fact]
    public void Revoke_UnknownPackage_ReportsNoChange()
    {
        var service = CreateService(out _);
        var raised = 0;
        service.PermissionsChanged += (_, _) => raised++;

        Assert.False(service.Revoke("Some.Unknown"));
        Assert.Equal(0, raised);
    }

    [Fact]
    public void HasAnyGrant_ReportsFixedAndCustomGrants()
    {
        var service = CreateService(out _);

        Assert.False(service.HasAnyGrant("Some.Plugin"));

        service.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);
        Assert.True(service.HasAnyGrant("Some.Plugin"));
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
