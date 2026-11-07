using System;
using System.IO;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class AppSettingsPathsTests
{
    [Fact]
    public void ResolveDataDirectory_EmptyValue_FallsBackToDefault()
    {
        var settings = new AppSettings { DataDirectory = null };

        Assert.Equal(
            AppSettingsService.DefaultDataDirectory,
            AppSettingsPaths.ResolveDataDirectory(settings));
    }

    [Fact]
    public void ResolveDataDirectory_WhitespaceValue_FallsBackToDefault()
    {
        var settings = new AppSettings { DataDirectory = "   " };

        Assert.Equal(
            AppSettingsService.DefaultDataDirectory,
            AppSettingsPaths.ResolveDataDirectory(settings));
    }

    [Fact]
    public void ResolveDataDirectory_ConfiguredValue_IsUsedVerbatim()
    {
        var directory = Path.Combine(Path.GetTempPath(), "aaw-data-" + Guid.NewGuid().ToString("N"));
        var settings = new AppSettings { DataDirectory = directory };

        Assert.Equal(Path.GetFullPath(directory), AppSettingsPaths.ResolveDataDirectory(settings));
    }

    [Fact]
    public void ResolveDataDirectory_SurroundingWhitespace_IsTrimmed()
    {
        var directory = Path.Combine(Path.GetTempPath(), "aaw-data-" + Guid.NewGuid().ToString("N"));
        var settings = new AppSettings { DataDirectory = "  " + directory + "  " };

        Assert.Equal(Path.GetFullPath(directory), AppSettingsPaths.ResolveDataDirectory(settings));
    }

    [Fact]
    public void ResolveDataDirectory_RelativeValue_IsMadeAbsolute()
    {
        var settings = new AppSettings { DataDirectory = "relative-data-folder" };

        var resolved = AppSettingsPaths.ResolveDataDirectory(settings);

        Assert.True(Path.IsPathFullyQualified(resolved));
        Assert.EndsWith("relative-data-folder", resolved, StringComparison.Ordinal);
    }

    [Fact]
    public void ResolveDataDirectory_NullSettings_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => AppSettingsPaths.ResolveDataDirectory(null!));
    }
}
