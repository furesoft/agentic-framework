using System;
using System.IO;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class PluginSettingsServiceTests
{
    [Fact]
    public void Constructor_NullSettings_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new PluginSettingsService(null!));
    }

    [Fact]
    public void GetSettings_UnknownPackage_ReturnsEmpty()
    {
        var service = CreateService(out _);

        Assert.Empty(service.GetSettings("Some.Plugin"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void GetSettings_BlankPackageId_Throws(string packageId)
    {
        var service = CreateService(out _);

        Assert.Throws<ArgumentException>(() => service.GetSettings(packageId));
    }

    [Fact]
    public void Set_NewValue_StoresAndSaves()
    {
        var service = CreateService(out var settings);

        service.Set("Some.Plugin", "endpoint", "http://localhost:1234");

        Assert.Equal("http://localhost:1234", service.GetSettings("Some.Plugin")["endpoint"]);
        Assert.Equal(1, settings.SaveCount);
    }

    [Fact]
    public void Set_LowerCasesThePackageId()
    {
        var service = CreateService(out var settings);

        service.Set("  Some.Plugin  ", "endpoint", "value");

        Assert.Equal("value", service.GetSettings("SOME.PLUGIN")["endpoint"]);
        Assert.True(settings.Current.PluginSettings.ContainsKey("some.plugin"));
    }

    [Fact]
    public void Set_TrimsTheKey()
    {
        var service = CreateService(out _);

        service.Set("Some.Plugin", "  endpoint  ", "value");

        Assert.Equal("value", service.GetSettings("Some.Plugin")["endpoint"]);
    }

    [Fact]
    public void Set_RepeatedEqualValue_DoesNotSaveOrRaise()
    {
        var service = CreateService(out var settings);
        var raised = 0;
        service.SettingsChanged += (_, _) => raised++;

        service.Set("Some.Plugin", "endpoint", "value");
        service.Set("Some.Plugin", "endpoint", "value");

        Assert.Equal(1, settings.SaveCount);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Set_ChangedValue_OverwritesAndSaves()
    {
        var service = CreateService(out var settings);

        service.Set("Some.Plugin", "endpoint", "first");
        service.Set("Some.Plugin", "endpoint", "second");

        Assert.Equal("second", service.GetSettings("Some.Plugin")["endpoint"]);
        Assert.Equal(2, settings.SaveCount);
    }

    [Fact]
    public void Set_KeyWithDifferentCasing_UpdatesTheSameEntry()
    {
        var service = CreateService(out var settings);

        service.Set("Some.Plugin", "Endpoint", "first");
        service.Set("Some.Plugin", "endpoint", "second");

        var values = settings.Current.PluginSettings["some.plugin"];

        Assert.Single(values);
        Assert.Equal("second", values["Endpoint"]);
    }

    [Fact]
    public void Set_RaisesSettingsChanged()
    {
        var service = CreateService(out _);
        var raised = 0;
        service.SettingsChanged += (_, _) => raised++;

        service.Set("Some.Plugin", "endpoint", "value");

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Remove_ExistingValue_DeletesItAndSaves()
    {
        var service = CreateService(out var settings);
        service.Set("Some.Plugin", "endpoint", "value");
        service.Set("Some.Plugin", "other", "value");

        var removed = service.Remove("Some.Plugin", "endpoint");

        Assert.True(removed);
        Assert.DoesNotContain("endpoint", service.GetSettings("Some.Plugin").Keys);
        Assert.Single(service.GetSettings("Some.Plugin"));
        Assert.Equal(3, settings.SaveCount);
    }

    [Fact]
    public void Remove_LastValue_DropsThePackageEntry()
    {
        var service = CreateService(out var settings);
        service.Set("Some.Plugin", "endpoint", "value");

        Assert.True(service.Remove("Some.Plugin", "endpoint"));
        Assert.False(settings.Current.PluginSettings.ContainsKey("some.plugin"));
    }

    [Fact]
    public void Remove_UnknownValue_ReturnsFalseAndDoesNotSave()
    {
        var service = CreateService(out var settings);

        Assert.False(service.Remove("Some.Plugin", "endpoint"));
        Assert.Equal(0, settings.SaveCount);
    }

    [Fact]
    public void Remove_KeyWithDifferentCasing_RemovesTheStoredEntry()
    {
        var service = CreateService(out _);
        service.Set("Some.Plugin", "Endpoint", "value");

        Assert.True(service.Remove("Some.Plugin", "endpoint"));
        Assert.Empty(service.GetSettings("Some.Plugin"));
    }

    [Fact]
    public void Remove_DifferentPackageId_LeavesValuesUntouched()
    {
        var service = CreateService(out _);
        service.Set("Some.Plugin", "endpoint", "value");

        Assert.False(service.Remove("Other.Plugin", "endpoint"));
        Assert.Equal("value", service.GetSettings("Some.Plugin")["endpoint"]);
    }

    [Fact]
    public void GetSettings_ReturnsACopy_CallerCannotMutateTheStore()
    {
        var service = CreateService(out var settings);
        service.Set("Some.Plugin", "endpoint", "value");

        var snapshot = service.GetSettings("Some.Plugin");
        ((System.Collections.Generic.IDictionary<string, string>)snapshot)["endpoint"] = "changed";

        Assert.Equal("value", settings.Current.PluginSettings["some.plugin"]["endpoint"]);
    }

    private static PluginSettingsService CreateService(out RecordingSettingsService settings)
    {
        settings = new RecordingSettingsService();

        return new PluginSettingsService(settings);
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
