using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the built-in plugins that read host state: clipboard, file search, git, processes,
/// notes and window context. All of them are faked here, so no test depends on the real desktop.
/// </summary>
public sealed class BuiltInContextPluginTests : IDisposable
{
    private readonly string _root;

    public BuiltInContextPluginTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "AvaloniaAgentWorkspace.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task ClipboardPlugin_ReturnsTextFromReader()
    {
        var plugin = new ClipboardPlugin(new FakeClipboardReader("hello"));

        Assert.Equal("hello", await plugin.ReadClipboardAsync());
    }

    [Fact]
    public async Task ClipboardPlugin_TruncatesLongTextAndSaysSo()
    {
        var text = new string('a', ClipboardPlugin.MaxCharacters + 500);
        var plugin = new ClipboardPlugin(new FakeClipboardReader(text));

        var result = await plugin.ReadClipboardAsync();

        Assert.StartsWith(new string('a', ClipboardPlugin.MaxCharacters), result, StringComparison.Ordinal);
        Assert.Contains(ClipboardPlugin.MaxCharacters.ToString(), result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClipboardPlugin_ReportsEmptyAndUnavailable()
    {
        Assert.Contains(
            "no text",
            await new ClipboardPlugin(new FakeClipboardReader(string.Empty)).ReadClipboardAsync(),
            StringComparison.OrdinalIgnoreCase);

        Assert.Contains(
            "not available",
            await new ClipboardPlugin().ReadClipboardAsync(),
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ClipboardPlugin_WritesThroughWriter()
    {
        var writer = new FakeClipboardWriter();
        var plugin = new ClipboardPlugin(writer: writer);

        var result = await plugin.WriteClipboardAsync("copied");

        Assert.Equal("copied", writer.Text);
        Assert.Contains("6", result, StringComparison.Ordinal);
    }

    [Fact]
    public void FileIOPlugin_SearchFiles_ReturnsPathAndLine()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "alpha\nneedle here\nomega\n");
        File.WriteAllText(Path.Combine(_root, "b.md"), "no match\n");

        var plugin = new FileIOPlugin(_root);
        var hits = plugin.SearchFiles("needle");

        var hit = Assert.Single(hits);
        Assert.StartsWith("a.txt:2:", hit, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("needle here", hit, StringComparison.Ordinal);
    }

    [Fact]
    public void FileIOPlugin_SearchFiles_HonoursGlobAndLimit()
    {
        File.WriteAllText(Path.Combine(_root, "a.txt"), "hit\nhit\nhit\n");
        File.WriteAllText(Path.Combine(_root, "a.md"), "hit\n");

        var plugin = new FileIOPlugin(_root);

        Assert.Equal(1, plugin.SearchFiles("hit", glob: "*.md").Count);

        var limited = plugin.SearchFiles("hit", maxResults: 1);

        // One hit plus the localized hint that the list was cut.
        Assert.Equal(2, limited.Count);
        Assert.Contains("Only the first 1", limited[1], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FileIOPlugin_SearchFiles_RejectsEmptyPattern()
    {
        var plugin = new FileIOPlugin(_root);

        Assert.Throws<ArgumentException>(() => plugin.SearchFiles("  "));
    }

    [Fact]
    public async Task FileIOPlugin_ReadFileRange_PrefixesLineNumbers()
    {
        File.WriteAllLines(Path.Combine(_root, "lines.txt"), ["one", "two", "three", "four"]);

        var plugin = new FileIOPlugin(_root);
        var result = await plugin.ReadFileRangeAsync("lines.txt", startLine: 2, lineCount: 2);

        var lines = result.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.Contains("two", lines[0], StringComparison.Ordinal);
        Assert.Contains("three", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task FileIOPlugin_ReadFileRange_ReturnsEmptyBeyondEnd()
    {
        File.WriteAllLines(Path.Combine(_root, "short.txt"), ["only"]);

        var plugin = new FileIOPlugin(_root);

        Assert.Equal(string.Empty, await plugin.ReadFileRangeAsync("short.txt", startLine: 99));
    }

    [Fact]
    public async Task FileIOPlugin_ReadFileRange_BlocksPathEscape()
    {
        var plugin = new FileIOPlugin(_root);

        await Assert.ThrowsAnyAsync<Exception>(() => plugin.ReadFileRangeAsync("../outside.txt"));
    }

    [Fact]
    public async Task GitPlugin_ReportsMissingRepository()
    {
        var plugin = new GitPlugin(_root);

        var status = await plugin.GitStatusAsync();

        Assert.Contains("repository", status, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GitPlugin_RejectsOptionLikeReference()
    {
        var plugin = new GitPlugin(_root);

        await Assert.ThrowsAsync<ArgumentException>(() => plugin.GitShowAsync("--exec=calc"));
    }

    [Fact]
    public async Task ProcessesPlugin_SortsAndLimits()
    {
        var provider = new FakeProcessProvider(
        [
            new ProcessSnapshot(1, "small", 10, TimeSpan.Zero),
            new ProcessSnapshot(2, "big", 5_000, TimeSpan.FromSeconds(5)),
            new ProcessSnapshot(3, "medium", 500, TimeSpan.FromSeconds(1)),
        ]);

        var plugin = new ProcessesPlugin(provider);

        var memory = (await plugin.ListProcessesAsync(top: 2)).Split(Environment.NewLine);
        Assert.Equal(2, memory.Length);
        Assert.Contains("big", memory[0], StringComparison.Ordinal);
        Assert.Contains("medium", memory[1], StringComparison.Ordinal);

        var byName = (await plugin.ListProcessesAsync(sortBy: "name")).Split(Environment.NewLine);
        Assert.Contains("big", byName[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessesPlugin_FindsByIdAndReportsMisses()
    {
        var provider = new FakeProcessProvider([new ProcessSnapshot(42, "agent", 1_024, TimeSpan.Zero)]);
        var plugin = new ProcessesPlugin(provider);

        Assert.Contains("agent", await plugin.GetProcessInfoAsync("42"), StringComparison.Ordinal);
        Assert.Contains("agent", await plugin.GetProcessInfoAsync("age"), StringComparison.Ordinal);
        Assert.Contains("No running process", await plugin.GetProcessInfoAsync("nope"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessesPlugin_ReportsDeniedWithoutProvider()
    {
        var plugin = new ProcessesPlugin();

        Assert.Contains("not available", await plugin.ListProcessesAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task NotesPlugin_RemembersAndRecalls()
    {
        var plugin = new NotesPlugin(Path.Combine(_root, "notes.json"));

        await plugin.RememberAsync("style", "tabs are evil");
        await plugin.RememberAsync("server", "runs on 8080");

        var all = await plugin.RecallAsync();
        Assert.Contains("tabs are evil", all, StringComparison.Ordinal);

        var filtered = await plugin.RecallAsync("sty");
        Assert.Contains("tabs are evil", filtered, StringComparison.Ordinal);
        Assert.DoesNotContain("8080", filtered, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NotesPlugin_ReplacesNoteOfTheSameTopic()
    {
        var plugin = new NotesPlugin(Path.Combine(_root, "notes.json"));

        await plugin.RememberAsync("style", "first");
        await plugin.RememberAsync("STYLE", "second");

        var result = await plugin.RecallAsync("style");

        Assert.Contains("second", result, StringComparison.Ordinal);
        Assert.DoesNotContain("first", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NotesPlugin_ReportsEmptyAndCorruptStore()
    {
        var path = Path.Combine(_root, "notes.json");
        var plugin = new NotesPlugin(path);

        Assert.Contains("No notes are stored", await plugin.RecallAsync(), StringComparison.OrdinalIgnoreCase);

        await File.WriteAllTextAsync(path, "{ not json");

        Assert.Contains("could not be read", await plugin.RecallAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WindowPlugin_ReportsUnsupportedHost()
    {
        var plugin = new WindowContextPlugin();

        Assert.Contains("cannot inspect windows", await plugin.GetActiveWindowAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("cannot inspect windows", await plugin.GetWindowTextAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WindowPlugin_DescribesActiveWindow()
    {
        var windows = new FakeWindowEnumerator(new WindowInfo(1, "Main Window", "app.exe"));
        var plugin = new WindowContextPlugin(windows);

        var result = await plugin.GetActiveWindowAsync();

        Assert.Contains("Main Window", result, StringComparison.Ordinal);
        Assert.Contains("app.exe", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WindowPlugin_FindsWindowByTitlePart()
    {
        var windows = new FakeWindowEnumerator(new WindowInfo(1, "Fehler beim Laden", "app.exe"), "dialog text");
        var plugin = new WindowContextPlugin(windows);

        Assert.Equal("dialog text", await plugin.GetWindowTextAsync("fehler"));
        Assert.Contains("No window matched", await plugin.GetWindowTextAsync("missing"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WindowPlugin_TruncatesLongWindowText()
    {
        var windows = new FakeWindowEnumerator(
            new WindowInfo(1, "Log", null),
            new string('x', WindowContextPlugin.MaxTextCharacters + 10));

        var plugin = new WindowContextPlugin(windows);
        var result = await plugin.GetWindowTextAsync();

        Assert.StartsWith(new string('x', WindowContextPlugin.MaxTextCharacters), result, StringComparison.Ordinal);
        Assert.Contains("truncated", result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WindowPlugin_DeliversScreenshotToUserOnlyInAutopilot()
    {
        var windows = new FakeWindowEnumerator(new WindowInfo(1, "Window", null));
        var capture = new FakeScreenCaptureService();
        var plugin = new WindowContextPlugin(windows, capture, () => true);
        var images = new List<ToolImage>();

        using var scope = ToolApprovalScope.Begin(new ToolApprovalContext("session", ToolApprovalMode.Autopilot));

        KernelContent content;
        using (ToolImageScope.Begin(images))
        {
            content = await plugin.ScreenshotAsync();
        }

        // Autopilot asks nobody, so the picture never reaches the model - the user still sees it.
        Assert.IsType<TextContent>(content);
        Assert.NotNull(capture.MonitorCalls);
        Assert.Single(images);
    }

    [Fact]
    public async Task WindowPlugin_SendsScreenshotToUserWithoutVision()
    {
        var capture = new FakeScreenCaptureService();
        var plugin = new WindowContextPlugin(null, capture, () => false);
        var images = new List<ToolImage>();

        KernelContent content;
        using (ToolImageScope.Begin(images))
        {
            content = await plugin.ScreenshotAsync();
        }

        // The model cannot read the picture, so it only gets a sentence - the user gets the image.
        Assert.IsType<TextContent>(content);
        Assert.NotNull(capture.MonitorCalls);
        var image = Assert.Single(images);
        Assert.Equal("image/png", image.MimeType);
        Assert.NotEmpty(image.Data);
    }

    [Fact]
    public async Task WindowPlugin_ReportsUndeliverableScreenshotWithoutSink()
    {
        var capture = new FakeScreenCaptureService();
        var plugin = new WindowContextPlugin(null, capture, () => false);

        var content = await plugin.ScreenshotAsync();

        var text = Assert.IsType<TextContent>(content);
        Assert.NotNull(capture.MonitorCalls);
        Assert.DoesNotContain("cannot read images", text.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task WindowPlugin_PrefersRequestVisionScope()
    {
        var capture = new FakeScreenCaptureService();

        // The profile model has no vision, but this request answers with a vision model.
        var plugin = new WindowContextPlugin(null, capture, () => false);
        var images = new List<ToolImage>();

        KernelContent content;
        using (ModelVisionScope.Begin(true))
        using (ToolImageScope.Begin(images))
        {
            content = await plugin.ScreenshotAsync();
        }

        Assert.IsType<ImageContent>(content);
        Assert.Empty(images);
    }

    [Fact]
    public async Task WindowPlugin_ReturnsImageAndPassesScalingLimit()
    {
        var capture = new FakeScreenCaptureService();
        var plugin = new WindowContextPlugin(null, capture, () => true);

        var content = await plugin.ScreenshotAsync();

        var image = Assert.IsType<ImageContent>(content);
        Assert.Equal("image/png", image.MimeType);
        Assert.NotNull(capture.MonitorCalls);
        Assert.Equal(WindowContextPlugin.MaxImageEdge, capture.LastMaxEdge);
    }

    [Fact]
    public async Task WindowPlugin_ReportsFailedCapture()
    {
        var capture = new FakeScreenCaptureService { Result = null };
        var plugin = new WindowContextPlugin(null, capture, () => true);

        var content = await plugin.ScreenshotAsync();

        Assert.IsType<TextContent>(content);
    }

    private sealed class FakeClipboardReader(string? text) : IClipboardReader
    {
        public Task<string?> ReadTextAsync(CancellationToken cancellationToken = default) => Task.FromResult(text);
    }

    private sealed class FakeClipboardWriter : IClipboardWriter
    {
        public string? Text { get; private set; }

        public Task SetTextAsync(string text, CancellationToken cancellationToken = default)
        {
            Text = text;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeProcessProvider(IReadOnlyList<ProcessSnapshot> snapshots) : IProcessSnapshotProvider
    {
        public IReadOnlyList<ProcessSnapshot> GetSnapshots() => snapshots;
    }

    private sealed class FakeWindowEnumerator(WindowInfo? foreground, string? text = null) : IWindowEnumerator
    {
        public bool IsSupported => true;

        public IReadOnlyList<WindowInfo> GetWindows()
            => foreground is null ? [] : [foreground];

        public WindowInfo? GetForegroundWindow() => foreground;

        public Task<string> GetWindowTextAsync(nint handle, CancellationToken cancellationToken = default)
            => Task.FromResult(text ?? string.Empty);
    }

    private sealed class FakeScreenCaptureService : IScreenCaptureService
    {
        public bool IsSupported => true;

        public byte[]? Result { get; init; } = [1, 2, 3];

        public int? MonitorCalls { get; private set; }

        public int LastMaxEdge { get; private set; }

        public Task<byte[]?> CaptureMonitorAsync(int monitorIndex, int maxEdge, CancellationToken cancellationToken = default)
        {
            MonitorCalls = monitorIndex;
            LastMaxEdge = maxEdge;
            return Task.FromResult(Result);
        }

        public Task<byte[]?> CaptureWindowAsync(nint handle, int maxEdge, CancellationToken cancellationToken = default)
            => Task.FromResult(Result);
    }
}
