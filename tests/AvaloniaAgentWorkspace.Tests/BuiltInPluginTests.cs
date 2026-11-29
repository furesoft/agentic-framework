using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class BuiltInPluginTests : IDisposable
{
    private readonly string _tempRoot;

    public BuiltInPluginTests()
    {
        _tempRoot = Path.Combine(
            Path.GetTempPath(),
            "AvaloniaAgentWorkspace.Tests",
            Guid.NewGuid().ToString("N"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Create_ReturnsAllExpectedPluginNames()
    {
        var plugins = BuiltInPlugins.Create(new FakeAppSettingsService());

        var names = plugins.Select(plugin => plugin.Name).ToArray();

        Assert.Equal(21, plugins.Count);
        Assert.Contains(BuiltInPlugins.TimePluginName, names);
        Assert.Contains(BuiltInPlugins.FilePluginName, names);
        Assert.Contains(BuiltInPlugins.GrepPluginName, names);
        Assert.Contains(BuiltInPlugins.HttpPluginName, names);
        Assert.Contains(BuiltInPlugins.SystemInfoPluginName, names);
        Assert.Contains(BuiltInPlugins.WebScraperPluginName, names);
        Assert.Contains(BuiltInPlugins.ClipboardPluginName, names);
        Assert.Contains(BuiltInPlugins.ProcessesPluginName, names);
        Assert.Contains(BuiltInPlugins.ProgramControlPluginName, names);
        Assert.Contains(BuiltInPlugins.InstalledProgramsPluginName, names);
        Assert.Contains(BuiltInPlugins.GitPluginName, names);
        Assert.Contains(BuiltInPlugins.NotesPluginName, names);
        Assert.Contains(BuiltInPlugins.WindowPluginName, names);
        Assert.Contains(BuiltInPlugins.UtcpBridgePluginName, names);
        Assert.Contains(BuiltInPlugins.TasksPluginName, names);
        Assert.Contains(BuiltInPlugins.ArchivePluginName, names);
        Assert.Contains(BuiltInPlugins.EnvironmentPluginName, names);
        Assert.Contains(BuiltInPlugins.OcrPluginName, names);
        Assert.Contains(BuiltInPlugins.QrCodePluginName, names);
        Assert.Contains(BuiltInPlugins.CostReportPluginName, names);
        Assert.Contains(BuiltInPlugins.KnowledgePluginName, names);
        foreach (var (_, plugin) in plugins)
        {
            if (plugin is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }

    [Fact]
    public void SystemInfoPlugin_GetOperatingSystem_ReturnsFilledValues()
    {
        var info = new SystemInfoPlugin().GetOperatingSystem();

        Assert.False(string.IsNullOrWhiteSpace(info.Description));
        Assert.False(string.IsNullOrWhiteSpace(info.Architecture));
        Assert.False(string.IsNullOrWhiteSpace(info.Runtime));
        Assert.False(string.IsNullOrWhiteSpace(info.MachineName));
    }

    [Fact]
    public void SystemInfoPlugin_GetCpuInfo_ReturnsPositiveProcessorCount()
    {
        var info = new SystemInfoPlugin().GetCpuInfo();

        Assert.True(info.LogicalProcessorCount >= 1);
        Assert.False(string.IsNullOrWhiteSpace(info.ProcessArchitecture));
    }

    [Fact]
    public void SystemInfoPlugin_GetMemoryInfo_ReturnsPositiveValues()
    {
        // GC.GetTotalMemory can legitimately report 0 while the heap is empty, so the test
        // keeps a live buffer allocated for the duration of the query.
        var buffer = new byte[1024 * 1024];

        var info = new SystemInfoPlugin().GetMemoryInfo();

        Assert.True(info.TotalAvailableBytes > 0);
        Assert.True(info.WorkingSetBytes > 0);
        Assert.True(info.ManagedHeapBytes > 0);

        GC.KeepAlive(buffer);
    }

    [Fact]
    public async Task SystemInfoPlugin_IsInvocableThroughKernel()
    {
        var kernel = Kernel.CreateBuilder().Build();
        kernel.Plugins.AddFromObject(new SystemInfoPlugin(), BuiltInPlugins.SystemInfoPluginName);

        var result = await kernel.InvokeAsync(BuiltInPlugins.SystemInfoPluginName, "get_cpu_info");
        var info = result.GetValue<SystemCpuInfo>();

        Assert.NotNull(info);
        Assert.True(info.LogicalProcessorCount >= 1);
    }

    [Fact]
    public void ResolveWorkspaceDirectory_UsesConfiguredDataDirectory()
    {
        var settings = new FakeAppSettingsService();
        settings.Current.DataDirectory = _tempRoot;

        var workspace = BuiltInPlugins.ResolveWorkspaceDirectory(settings);

        Assert.Equal(Path.Combine(_tempRoot, "workspace"), workspace);
    }

    [Fact]
    public async Task Plugins_AreInvocableThroughKernel()
    {
        var kernel = Kernel.CreateBuilder().Build();

        foreach (var (name, plugin) in BuiltInPlugins.Create(new FakeAppSettingsService()))
        {
            kernel.Plugins.AddFromObject(plugin, name);
        }

        var result = await kernel.InvokeAsync(BuiltInPlugins.TimePluginName, "get_current_time");
        var value = result.GetValue<string>();

        Assert.False(string.IsNullOrWhiteSpace(value));
        Assert.Contains("T", value);
    }

    [Fact]
    public void TimePlugin_GetCurrentTime_IsIsoFormatted()
    {
        var plugin = new TimePlugin();

        var value = plugin.GetCurrentTime("UTC");

        var parsed = DateTimeOffset.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(TimeSpan.Zero, parsed.Offset);
        Assert.True((DateTimeOffset.UtcNow - parsed).Duration() < TimeSpan.FromMinutes(5));
    }

    [Fact]
    public void TimePlugin_GetCurrentDate_ReturnsTenCharacterDate()
    {
        var date = new TimePlugin().GetCurrentDate();

        Assert.Equal(10, date.Length);
        Assert.True(DateTime.TryParseExact(
            date,
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out _));
    }

    [Fact]
    public void TimePlugin_GetCurrentTime_ThrowsForUnknownTimeZone()
    {
        var plugin = new TimePlugin();

        Assert.Throws<ArgumentException>(() => plugin.GetCurrentTime("Mars/Olympus_Mons"));
    }

    [Fact]
    public void TimePlugin_GetCurrentWeekday_ThrowsForUnknownCulture()
    {
        var plugin = new TimePlugin();

        Assert.Throws<ArgumentException>(() => plugin.GetCurrentWeekday(culture: "xx-NotACulture"));
    }

    [Fact]
    public async Task FileIOPlugin_WriteAndRead_RoundTrips()
    {
        var plugin = new FileIOPlugin(_tempRoot);

        await plugin.WriteTextAsync("notes/todo.md", "hallo welt");

        Assert.True(plugin.PathExists("notes/todo.md"));
        Assert.Equal("hallo welt", await plugin.ReadTextAsync("notes/todo.md"));
    }

    [Fact]
    public async Task FileIOPlugin_ListFiles_ListsDirectChildrenOnly()
    {
        var plugin = new FileIOPlugin(_tempRoot);
        await plugin.WriteTextAsync("a.txt", "a");
        await plugin.WriteTextAsync("sub/b.txt", "b");

        var entries = plugin.ListFiles();

        Assert.Equal(["a.txt", "sub"], entries.Order(StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public async Task FileIOPlugin_ListFiles_ListsNestedChildrenOnRequest()
    {
        var plugin = new FileIOPlugin(_tempRoot);
        await plugin.WriteTextAsync("sub/b.txt", "b");

        var entries = plugin.ListFiles("sub");

        Assert.Equal([Path.Combine("sub", "b.txt")], entries.ToArray());
    }

    [Fact]
    public void FileIOPlugin_ListFiles_ReturnsEmptyForMissingDirectory()
    {
        var plugin = new FileIOPlugin(_tempRoot);

        Assert.Empty(plugin.ListFiles("does-not-exist"));
    }

    [Theory]
    [InlineData("../outside.txt")]
    [InlineData("nested/../../outside.txt")]
    public async Task FileIOPlugin_RejectsPathsOutsideRoot(string relativePath)
    {
        var plugin = new FileIOPlugin(_tempRoot);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => plugin.WriteTextAsync(relativePath, "nope"));
    }

    [Fact]
    public void FileIOPlugin_RejectsAbsolutePaths()
    {
        var plugin = new FileIOPlugin(_tempRoot);
        var absolutePath = Path.Combine(Path.GetTempPath(), "outside.txt");

        Assert.Throws<UnauthorizedAccessException>(() => plugin.PathExists(absolutePath));
    }

    [Fact]
    public void FileIOPlugin_DeleteFile_RefusesDirectories()
    {
        var plugin = new FileIOPlugin(_tempRoot);
        Directory.CreateDirectory(Path.Combine(_tempRoot, "folder"));

        Assert.Throws<UnauthorizedAccessException>(() => plugin.DeleteFile("folder"));
    }

    [Fact]
    public async Task FileIOPlugin_DeleteFile_RemovesFile()
    {
        var plugin = new FileIOPlugin(_tempRoot);
        await plugin.WriteTextAsync("temp.txt", "x");

        Assert.True(plugin.DeleteFile("temp.txt"));
        Assert.False(plugin.DeleteFile("temp.txt"));
    }

    [Fact]
    public async Task FileIOPlugin_SendImage_PublishesPictureAndReturnsText()
    {
        var plugin = new FileIOPlugin(_tempRoot);
        Directory.CreateDirectory(_tempRoot);
        await File.WriteAllBytesAsync(Path.Combine(_tempRoot, "chart.png"), [0x89, 0x50, 0x4E, 0x47]);
        var images = new List<ToolImage>();

        string result;
        using (ToolImageScope.Begin(images))
        {
            result = await plugin.SendImageAsync("chart.png");
        }

        var image = Assert.Single(images);
        Assert.Equal("image/png", image.MimeType);
        Assert.Equal("chart.png", image.FileName);
        Assert.Contains("chart.png", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FileIOPlugin_SendImage_RejectsNonImagesAndMissingFiles()
    {
        var plugin = new FileIOPlugin(_tempRoot);
        await plugin.WriteTextAsync("notes.txt", "text");
        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            var notAnImage = await plugin.SendImageAsync("notes.txt");
            var missing = await plugin.SendImageAsync("missing.png");

            Assert.Contains("notes.txt", notAnImage, StringComparison.Ordinal);
            Assert.Contains("missing.png", missing, StringComparison.Ordinal);
        }

        Assert.Empty(images);
    }

    [Theory]
    [InlineData("not-a-url")]
    [InlineData("file:///c:/windows/win.ini")]
    [InlineData("ftp://example.com/file")]
    public async Task HttpPlugin_RejectsUnsupportedUrls(string url)    {
        using var plugin = new HttpPlugin();

        await Assert.ThrowsAsync<ArgumentException>(() => plugin.HttpGetAsync(url));
    }

    private sealed class FakeAppSettingsService : IAppSettingsService
    {
        public AppSettings Current { get; } = new();

        public string SettingsPath => Path.Combine(Path.GetTempPath(), "fake-appsettings.user.json");

        public void Load()
        {
        }

        public void Save()
        {
        }
    }
}
