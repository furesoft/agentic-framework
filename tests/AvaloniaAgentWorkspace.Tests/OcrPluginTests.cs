using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the OCR plugin. The engine itself lives in the host, so the tests drive it through a fake
/// and only look at the surrounding behaviour: unsupported host, missing file, wrong file type and
/// the two happy paths.
/// </summary>
public sealed class OcrPluginTests : IDisposable
{
    private readonly string _root;

    public OcrPluginTests()
    {
        _root = Path.Combine(
            Path.GetTempPath(),
            "AvaloniaAgentWorkspace.Tests",
            "ocr-" + Guid.NewGuid().ToString("N"));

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
    public void Permissions_AllowScreenAndFiles()
    {
        var plugin = new OcrPlugin(_root, new FakeOcr("text"));

        Assert.Equal(PluginPermission.Screen | PluginPermission.FileSystem, plugin.Permissions);
    }

    [Fact]
    public void KernelFunctions_AreNamedAfterReadVerbs()
    {
        Assert.Equal(
            "read_image_text",
            typeof(OcrPlugin).GetMethod(nameof(OcrPlugin.ReadImageTextAsync))!
                .GetCustomAttribute<KernelFunctionAttribute>()!.Name);
        Assert.Equal(
            "read_screen_text",
            typeof(OcrPlugin).GetMethod(nameof(OcrPlugin.ReadScreenTextAsync))!
                .GetCustomAttribute<KernelFunctionAttribute>()!.Name);
    }

    [Fact]
    public async Task ReadImageText_ReturnsRecognizedText()
    {
        File.WriteAllBytes(Path.Combine(_root, "scan.png"), [1, 2, 3]);
        var plugin = new OcrPlugin(_root, new FakeOcr("Hello from the picture"));

        var result = await plugin.ReadImageTextAsync("scan.png");

        Assert.Equal("Hello from the picture", result);
    }

    [Fact]
    public async Task ReadImageText_ReportsMissingEngine()
    {
        var plugin = new OcrPlugin(_root);

        var result = await plugin.ReadImageTextAsync("scan.png");

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task ReadImageText_ReportsUnsupportedEngine()
    {
        File.WriteAllBytes(Path.Combine(_root, "scan.png"), [1, 2, 3]);
        var plugin = new OcrPlugin(_root, new FakeOcr("text") { Supported = false });

        var result = await plugin.ReadImageTextAsync("scan.png");

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task ReadImageText_ReportsMissingFile()
    {
        var plugin = new OcrPlugin(_root, new FakeOcr("text"));

        var result = await plugin.ReadImageTextAsync("missing.png");

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task ReadImageText_RejectsNonImageFiles()
    {
        File.WriteAllText(Path.Combine(_root, "notes.txt"), "plain text");
        var plugin = new OcrPlugin(_root, new FakeOcr("text"));

        var result = await plugin.ReadImageTextAsync("notes.txt");

        Assert.Contains("picture", result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadImageText_ReportsEmptyResult()
    {
        File.WriteAllBytes(Path.Combine(_root, "blank.png"), [1, 2, 3]);
        var plugin = new OcrPlugin(_root, new FakeOcr(null));

        var result = await plugin.ReadImageTextAsync("blank.png");

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task ReadImageText_TruncatesLongText()
    {
        File.WriteAllBytes(Path.Combine(_root, "long.png"), [1, 2, 3]);
        var plugin = new OcrPlugin(_root, new FakeOcr(new string('x', OcrPlugin.MaxCharacters + 500)));

        var result = await plugin.ReadImageTextAsync("long.png");

        Assert.True(result.Length < OcrPlugin.MaxCharacters + 500);
    }

    [Fact]
    public async Task ReadScreenText_ReturnsTextOfTheWindow()
    {
        var handle = (nint)42;
        var plugin = new OcrPlugin(
            _root,
            new FakeOcr("window content"),
            new FakeCapture(),
            new FakeWindows(new WindowInfo(handle, "Invoice 42")));

        var result = await plugin.ReadScreenTextAsync("Invoice");

        Assert.Contains("window content", result);
        Assert.Contains("Invoice 42", result);
    }

    [Fact]
    public async Task ReadScreenText_ReportsUnknownWindow()
    {
        var plugin = new OcrPlugin(
            _root,
            new FakeOcr("text"),
            new FakeCapture(),
            new FakeWindows(new WindowInfo((nint)7, "Something else")));

        var result = await plugin.ReadScreenTextAsync("Invoice");

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public async Task ReadScreenText_ReportsMissingCapture()
    {
        var plugin = new OcrPlugin(_root, new FakeOcr("text"));

        var result = await plugin.ReadScreenTextAsync();

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    private sealed class FakeOcr(string? text) : IOcrService
    {
        public bool Supported { get; init; } = true;

        public bool IsSupported => Supported;

        public Task<string?> RecognizeAsync(byte[] imageData, CancellationToken cancellationToken = default)
            => Task.FromResult(text);
    }

    private sealed class FakeCapture : IScreenCaptureService
    {
        public bool IsSupported => true;

        public Task<byte[]?> CaptureMonitorAsync(int monitorIndex, int maxEdge, CancellationToken cancellationToken = default)
            => Task.FromResult<byte[]?>([1, 2, 3]);

        public Task<byte[]?> CaptureWindowAsync(nint handle, int maxEdge, CancellationToken cancellationToken = default)
            => Task.FromResult<byte[]?>([1, 2, 3]);
    }

    private sealed class FakeWindows(WindowInfo window) : IWindowEnumerator
    {
        public bool IsSupported => true;

        public IReadOnlyList<WindowInfo> GetWindows() => [window];

        public WindowInfo? GetForegroundWindow() => window;

        public Task<string> GetWindowTextAsync(nint handle, CancellationToken cancellationToken = default)
            => Task.FromResult(string.Empty);
    }
}
