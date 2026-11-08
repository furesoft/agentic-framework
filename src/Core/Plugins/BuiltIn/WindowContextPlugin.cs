using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Gives the model eyes on the desktop: which window is active, what stands in it and what it looks
/// like. Answers "why does this error appear?" without the user describing the screen.
/// </summary>
/// <remarks>
/// The three functions climb a cost ladder and should be used in that order: title (cheap), window
/// text through UI Automation (medium), screenshot (expensive). A screenshot is additionally gated:
/// in <see cref="ToolApprovalMode.Autopilot"/> nobody is asked before the tool runs, so the picture
/// is taken but stays on the machine - it goes to the user only and the model gets a sentence
/// instead. What happens to the picture otherwise depends on the model: a vision model receives it
/// as content, any other model only passes it on to the user. All limits and refusals are returned
/// as localized text, never as exceptions.
/// </remarks>
public sealed class WindowContextPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Window";

    /// <summary>Maximum length of the text read from one window.</summary>
    public const int MaxTextCharacters = 4_000;

    /// <summary>Longest edge of a screenshot in pixels; smaller images cost fewer tokens.</summary>
    public const int MaxImageEdge = 1_600;

    private const string DefaultNotSupported = "This host cannot inspect windows.";
    private const string DefaultSentToUser = "The screenshot was taken and handed to the user. You cannot read images, so do not describe its content - say that it was sent, and offer to read the window text instead.";
    private const string DefaultDeliveryUnavailable = "The screenshot was taken, but this channel cannot deliver images to the user.";
    private const string DefaultSentToUserAutopilot = "The screenshot was taken and handed to the user only; it never reaches you. You cannot read images, so do not describe its content - just confirm it was sent, and offer to read the window text instead.";
    private const string DefaultNotFound = "No window matched that title.";
    private const string DefaultCaptureFailed = "The screen could not be captured.";

    private readonly IWindowEnumerator? _windows;
    private readonly IScreenCaptureService? _capture;
    private readonly Func<bool>? _supportsVision;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="WindowContextPlugin"/> class.</summary>
    /// <param name="windows">Window source; optional for hosts without a desktop.</param>
    /// <param name="capture">Screenshot source; optional.</param>
    /// <param name="supportsVision">Tells whether the active model can read images; used when no request scope is active.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public WindowContextPlugin(
        IWindowEnumerator? windows = null,
        IScreenCaptureService? capture = null,
        Func<bool>? supportsVision = null,
        ILocalizationService? localization = null)
    {
        _windows = windows;
        _capture = capture;
        _supportsVision = supportsVision;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.Screen;

    /// <summary>Describes the window that currently has the focus.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Title and process of the foreground window, or a localized hint.</returns>
    [KernelFunction("get_active_window")]
    [Description("Tells which window currently has the focus, including the owning process. Use it when the user says 'this window' or 'the window I have open'.")]
    public Task<string> GetActiveWindowAsync(CancellationToken cancellationToken = default)
    {
        if (_windows is null || !_windows.IsSupported)
        {
            return Task.FromResult(NotSupported());
        }

        var window = _windows.GetForegroundWindow();

        if (window is null)
        {
            return Task.FromResult(NotFound(string.Empty));
        }

        return Task.FromResult(Describe(window));
    }

    /// <summary>Reads the visible text of a window.</summary>
    /// <param name="titlePart">Part of the window title; empty means the foreground window.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The window text, truncated to <see cref="MaxTextCharacters"/> characters.</returns>
    [KernelFunction("get_window_text")]
    [Description("Reads the visible text of a window, for example an error dialog or a form. Cheaper than a screenshot and works with every model. Omit the title to read the foreground window.")]
    public async Task<string> GetWindowTextAsync(
        [Description("Part of the window title, e.g. 'Error'. Omit for the foreground window.")] string? titlePart = null,
        CancellationToken cancellationToken = default)
    {
        if (_windows is null || !_windows.IsSupported)
        {
            return NotSupported();
        }

        var window = FindWindow(titlePart);

        if (window is null)
        {
            return NotFound(titlePart ?? string.Empty);
        }

        var text = await _windows
            .GetWindowTextAsync(window.Handle, cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(text))
        {
            return Text("Plugin.BuiltIn.Window.NoText", "The window exposes no readable text.")
                + Environment.NewLine + Describe(window);
        }

        var trimmed = text.Trim();

        if (trimmed.Length <= MaxTextCharacters)
        {
            return trimmed;
        }

        var notice = _localization?.Get(
            "Plugin.BuiltIn.Window.Truncated",
            MaxTextCharacters,
            trimmed.Length)
            ?? $"The text was truncated: {MaxTextCharacters} of {trimmed.Length} characters.";

        return trimmed[..MaxTextCharacters] + Environment.NewLine + notice;
    }

    /// <summary>Captures a monitor and hands the picture to the user.</summary>
    /// <param name="monitor">Zero based monitor index.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The screenshot as an image, or a localized hint when it is not allowed or possible.</returns>
    [KernelFunction("screenshot")]
    [Description("Takes a screenshot of a monitor and sends it to the user. Expensive: only use it when the window text is not enough.")]
    public Task<KernelContent> ScreenshotAsync(
        [Description("Zero based monitor index; 0 is the main monitor.")] int monitor = 0,
        CancellationToken cancellationToken = default)
        => GuardedCaptureAsync(
            maximum => _capture!.CaptureMonitorAsync(Math.Max(0, monitor), maximum, cancellationToken),
            cancellationToken);

    /// <summary>Captures a single window and hands the picture to the user.</summary>
    /// <param name="titlePart">Part of the window title.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The screenshot as an image, or a localized hint when it is not allowed or possible.</returns>
    [KernelFunction("screenshot_window")]
    [Description("Takes a screenshot of one window and sends it to the user. Preferred over a full monitor screenshot because it shows less private content. Expensive.")]
    public Task<KernelContent> ScreenshotWindowAsync(
        [Description("Part of the window title, e.g. 'Error'.")] string titlePart,
        CancellationToken cancellationToken = default)
    {
        if (_windows is null || !_windows.IsSupported)
        {
            return Task.FromResult(TextContent(NotSupported()));
        }

        var window = FindWindow(titlePart);

        if (window is null)
        {
            return Task.FromResult(TextContent(NotFound(titlePart)));
        }

        return GuardedCaptureAsync(
            maximum => _capture!.CaptureWindowAsync(window.Handle, maximum, cancellationToken),
            cancellationToken);
    }

    private async Task<KernelContent> GuardedCaptureAsync(
        Func<int, Task<byte[]?>> capture,
        CancellationToken cancellationToken)
    {
        if (_capture is null || !_capture.IsSupported)
        {
            return TextContent(NotSupported());
        }

        // Autopilot runs tools without asking, so nobody consented to screen content leaving the
        // machine. The picture is still taken, but only for the user: the model never sees it.
        var localOnly = ToolApprovalScope.Current?.Mode == ToolApprovalMode.Autopilot;

        var data = await capture(MaxImageEdge).ConfigureAwait(false);

        if (data is null or { Length: 0 })
        {
            return TextContent(Text("Plugin.BuiltIn.Window.CaptureFailed", DefaultCaptureFailed));
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (localOnly)
        {
            return ToolImageScope.Publish(data, "image/png")
                ? TextContent(Text("Plugin.BuiltIn.Window.SentToUserAutopilot", DefaultSentToUserAutopilot))
                : TextContent(Text("Plugin.BuiltIn.Window.DeliveryUnavailable", DefaultDeliveryUnavailable));
        }

        // A model without vision cannot read the picture, and providers that do not support images
        // reject the request once one is in the conversation. Such a model still gets to take the
        // screenshot - it is handed to the user and the model receives a sentence instead.
        if (!SupportsVision())
        {
            return ToolImageScope.Publish(data, "image/png")
                ? TextContent(Text("Plugin.BuiltIn.Window.SentToUser", DefaultSentToUser))
                : TextContent(Text("Plugin.BuiltIn.Window.DeliveryUnavailable", DefaultDeliveryUnavailable));
        }

        return new ImageContent(data, "image/png");
    }

    private WindowInfo? FindWindow(string? titlePart)
    {
        var windows = _windows!.GetWindows();

        if (string.IsNullOrWhiteSpace(titlePart))
        {
            return _windows.GetForegroundWindow()
                ?? windows.FirstOrDefault(static window => !string.IsNullOrWhiteSpace(window.Title));
        }

        return windows.FirstOrDefault(window =>
            window.Title.Contains(titlePart.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static string Describe(WindowInfo window)
    {
        var owner = string.IsNullOrWhiteSpace(window.ProcessName)
            ? string.Empty
            : $" ({window.ProcessName})";

        return $"{window.Title}{owner}";
    }

    private string NotSupported() => Text("Plugin.BuiltIn.Window.NotSupported", DefaultNotSupported);

    /// <summary>
    /// Whether the answering model can read images. The request scope wins, because a session may
    /// answer with a different model than the active profile.
    /// </summary>
    private bool SupportsVision() => ModelVisionScope.Current ?? _supportsVision?.Invoke() ?? true;


    private string NotFound(string titlePart)
        => _localization?.Get("Plugin.BuiltIn.Window.NotFound", titlePart) ?? DefaultNotFound;

    private string Text(string key, string fallback) => _localization?[key] ?? fallback;

    private static KernelContent TextContent(string text) => new TextContent(text);
}
