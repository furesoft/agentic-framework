using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Reads text out of pictures so a model without vision can still answer questions about an image.
/// </summary>
/// <remarks>
/// The tool sits between the cheap text tools and the expensive screenshot: a painted user
/// interface, a photo of a document or a scanned form exposes no window text, but its characters can
/// be recognized locally. Two sources are covered - a file in the workspace and the pixels of a
/// window the user points at. Nothing is uploaded: the engine of the operating system runs the
/// recognition, and a missing engine is reported as localized text instead of an exception.
/// </remarks>
public sealed class OcrPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Ocr";

    /// <summary>Maximum number of characters handed to the model; longer text is truncated.</summary>
    public const int MaxCharacters = 4_000;

    /// <summary>Pictures larger than this are not read; 20 MB is plenty for a scan or a photo.</summary>
    public const long MaxImageBytes = 20 * 1024 * 1024;

    /// <summary>Longest edge of a captured window in pixels; recognition does not need more.</summary>
    public const int MaxImageEdge = 1_600;

    private const string DefaultNotSupported = "This host cannot recognize text in pictures.";
    private const string DefaultNotFound = "No file found at that path.";
    private const string DefaultNotAnImage = "That file is not a picture this tool can read. Supported: png, jpg, jpeg, bmp, gif, tif, tiff, webp.";
    private const string DefaultNoText = "The picture contains no recognizable text.";
    private const string DefaultCaptureFailed = "The screen could not be captured.";
    private const string DefaultWindowNotFound = "No window matched that title.";

    private readonly string _root;
    private readonly StringComparison _pathComparison;
    private readonly IOcrService? _ocr;
    private readonly IScreenCaptureService? _capture;
    private readonly IWindowEnumerator? _windows;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="OcrPlugin"/> class.</summary>
    /// <param name="rootDirectory">Workspace root the file function is limited to.</param>
    /// <param name="ocr">Recognition engine; optional, a null value yields a localized hint.</param>
    /// <param name="capture">Screenshot source for reading a window; optional.</param>
    /// <param name="windows">Window source used to find a window by title; optional.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public OcrPlugin(
        string rootDirectory,
        IOcrService? ocr = null,
        IScreenCaptureService? capture = null,
        IWindowEnumerator? windows = null,
        ILocalizationService? localization = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        _root = Path.GetFullPath(rootDirectory);
        _pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        _ocr = ocr;
        _capture = capture;
        _windows = windows;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.Screen | PluginPermission.FileSystem;

    /// <summary>Reads the text of a picture file inside the workspace.</summary>
    /// <param name="relativePath">Path of the picture relative to the workspace root.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recognized text, or a localized hint when there is none.</returns>
    [KernelFunction("read_image_text")]
    [Description("Reads the text inside a picture file of the workspace with optical character recognition. Use it when the user sent or references a screenshot, a scan or a photo and the model cannot read images itself.")]
    public async Task<string> ReadImageTextAsync(
        [Description("Path of the picture relative to the workspace root, e.g. 'attachments/receipt.png'.")] string relativePath,
        CancellationToken cancellationToken = default)
    {
        if (_ocr is null || !_ocr.IsSupported)
        {
            return Text("Plugin.BuiltIn.Ocr.NotSupported", DefaultNotSupported);
        }

        var fullPath = ResolvePath(relativePath);

        if (!File.Exists(fullPath))
        {
            return Text("Plugin.BuiltIn.Ocr.NotFound", DefaultNotFound);
        }

        if (ResolveImageMimeType(fullPath) is null)
        {
            return Text("Plugin.BuiltIn.Ocr.NotAnImage", DefaultNotAnImage);
        }

        if (new FileInfo(fullPath).Length > MaxImageBytes)
        {
            return _localization?.Get("Plugin.BuiltIn.Ocr.ImageTooLarge", MaxImageBytes / (1024 * 1024))
                ?? $"The picture is larger than {MaxImageBytes / (1024 * 1024)} MB and was not read.";
        }

        byte[] data;

        try
        {
            data = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Text("Plugin.BuiltIn.Ocr.NotFound", DefaultNotFound);
        }

        return await RecognizeAsync(data, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Reads the text of a window from its pixels.</summary>
    /// <param name="titlePart">Part of the window title; empty means the foreground window.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The recognized text, or a localized hint when there is none.</returns>
    [KernelFunction("read_screen_text")]
    [Description("Captures a window and reads its text with optical character recognition. Use it when the window text is empty, for example for painted user interfaces or a document viewer, and the model cannot read images.")]
    public async Task<string> ReadScreenTextAsync(
        [Description("Part of the window title, e.g. 'Invoice'. Omit for the active window.")] string? titlePart = null,
        CancellationToken cancellationToken = default)
    {
        if (_ocr is null || !_ocr.IsSupported)
        {
            return Text("Plugin.BuiltIn.Ocr.NotSupported", DefaultNotSupported);
        }

        if (_capture is null || !_capture.IsSupported || _windows is null || !_windows.IsSupported)
        {
            return Text("Plugin.BuiltIn.Ocr.NotSupported", DefaultNotSupported);
        }

        var window = FindWindow(titlePart);

        if (window is null)
        {
            return Text("Plugin.BuiltIn.Ocr.WindowNotFound", DefaultWindowNotFound);
        }

        var data = await _capture
            .CaptureWindowAsync(window.Handle, MaxImageEdge, cancellationToken)
            .ConfigureAwait(false);

        if (data is null or { Length: 0 })
        {
            return Text("Plugin.BuiltIn.Ocr.CaptureFailed", DefaultCaptureFailed);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var text = await RecognizeAsync(data, cancellationToken).ConfigureAwait(false);

        return text + Environment.NewLine + Describe(window);
    }

    private async Task<string> RecognizeAsync(byte[] data, CancellationToken cancellationToken)
    {
        string? text;

        try
        {
            text = await _ocr!.RecognizeAsync(data, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return _localization?.Get("Plugin.BuiltIn.Ocr.NotSupported", DefaultNotSupported)
                ?? DefaultNotSupported;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            return Text("Plugin.BuiltIn.Ocr.NoText", DefaultNoText);
        }

        var trimmed = text.Trim();

        if (trimmed.Length <= MaxCharacters)
        {
            return trimmed;
        }

        var notice = _localization?.Get(
            "Plugin.BuiltIn.Ocr.Truncated",
            MaxCharacters,
            trimmed.Length)
            ?? $"The text was truncated: {MaxCharacters} of {trimmed.Length} characters.";

        return trimmed[..MaxCharacters] + Environment.NewLine + notice;
    }

    private WindowInfo? FindWindow(string? titlePart)
    {
        if (_windows is null || !_windows.IsSupported)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(titlePart))
        {
            return _windows.GetForegroundWindow();
        }

        var needle = titlePart.Trim();

        return _windows
            .GetWindows()
            .FirstOrDefault(window =>
                !string.IsNullOrEmpty(window.Title)
                && window.Title.Contains(needle, StringComparison.OrdinalIgnoreCase));
    }

    private static string Describe(WindowInfo window)
    {
        var process = string.IsNullOrWhiteSpace(window.ProcessName)
            ? string.Empty
            : $" ({window.ProcessName})";

        return $"[{window.Title}{process}]";
    }

    private static string? ResolveImageMimeType(string fullPath) => Path
        .GetExtension(fullPath)
        .ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".gif" => "image/gif",
        ".webp" => "image/webp",
        ".bmp" => "image/bmp",
        ".tif" or ".tiff" => "image/tiff",
        _ => null,
    };

    private string Text(string key, string fallback)
    {
        var value = _localization?.Get(key);

        return string.IsNullOrWhiteSpace(value) || string.Equals(value, key, StringComparison.Ordinal)
            ? fallback
            : value;
    }

    private string ResolvePath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        var candidate = Path.GetFullPath(Path.Combine(_root, relativePath));

        if (!IsInsideRoot(candidate))
        {
            throw new UnauthorizedAccessException(
                $"Path '{relativePath}' resolves outside the plugin workspace root.");
        }

        return candidate;
    }

    private bool IsInsideRoot(string fullPath)
    {
        if (fullPath.Equals(_root, _pathComparison))
        {
            return true;
        }

        var rootWithSeparator = _root.EndsWith(Path.DirectorySeparatorChar)
            ? _root
            : _root + Path.DirectorySeparatorChar;

        return fullPath.StartsWith(rootWithSeparator, _pathComparison);
    }
}
