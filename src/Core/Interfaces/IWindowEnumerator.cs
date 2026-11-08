using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>One top level window of the desktop.</summary>
/// <param name="Handle">Native window handle.</param>
/// <param name="Title">Window title as shown in the task bar.</param>
/// <param name="ProcessName">Process that owns the window, when it could be read.</param>
public sealed record WindowInfo(nint Handle, string Title, string? ProcessName = null);

/// <summary>
/// Lists the windows of the desktop and reads their text. Split from the plugin so tests can work
/// without a desktop and so a non-Windows host can supply an empty implementation.
/// </summary>
public interface IWindowEnumerator
{
    /// <summary>Gets a value indicating whether the current host can enumerate windows.</summary>
    bool IsSupported { get; }

    /// <summary>Gets the visible top level windows.</summary>
    /// <returns>The windows, in no particular order.</returns>
    IReadOnlyList<WindowInfo> GetWindows();

    /// <summary>Gets the window that currently has the focus.</summary>
    /// <returns>The foreground window, or <see langword="null"/> when none was found.</returns>
    WindowInfo? GetForegroundWindow();

    /// <summary>Reads the visible text of a window, for example through UI Automation.</summary>
    /// <param name="handle">Native window handle.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The text, or an empty string when the window exposes none.</returns>
    Task<string> GetWindowTextAsync(nint handle, CancellationToken cancellationToken = default);
}

/// <summary>
/// Captures the screen into PNG bytes. The implementation is expected to scale the result down to
/// <paramref name="maxEdge"/> pixels on its longest edge, because the scaling needs the very image
/// library the host already uses.
/// </summary>
public interface IScreenCaptureService
{
    /// <summary>Gets a value indicating whether the host can capture the screen.</summary>
    bool IsSupported { get; }

    /// <summary>Captures one monitor.</summary>
    /// <param name="monitorIndex">Zero based monitor index.</param>
    /// <param name="maxEdge">Longest edge of the returned image in pixels.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>PNG bytes, or <see langword="null"/> when the capture failed.</returns>
    Task<byte[]?> CaptureMonitorAsync(
        int monitorIndex,
        int maxEdge,
        CancellationToken cancellationToken = default);

    /// <summary>Captures a single window.</summary>
    /// <param name="handle">Native window handle.</param>
    /// <param name="maxEdge">Longest edge of the returned image in pixels.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>PNG bytes, or <see langword="null"/> when the capture failed.</returns>
    Task<byte[]?> CaptureWindowAsync(
        nint handle,
        int maxEdge,
        CancellationToken cancellationToken = default);
}
