using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Reads the open top level windows through the Win32 API. Used by the window context plugin:
/// the title alone already tells the model what the user is looking at, without an image.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32WindowEnumerator : IWindowEnumerator
{
    // A runaway window list would only cost tokens, so the enumeration stops at a sane number.
    private const int MaxWindows = 200;

    public bool IsSupported => OperatingSystem.IsWindows();

    public IReadOnlyList<WindowInfo> GetWindows()
    {
        if (!IsSupported)
        {
            return Array.Empty<WindowInfo>();
        }

        var result = new List<WindowInfo>();

        EnumWindows(
            (handle, _) =>
            {
                if (result.Count >= MaxWindows)
                {
                    return false;
                }

                if (!IsWindowVisible(handle))
                {
                    return true;
                }

                var title = ReadTitle(handle);
                if (string.IsNullOrWhiteSpace(title))
                {
                    return true;
                }

                result.Add(new WindowInfo(handle, title, ReadProcessName(handle)));
                return true;
            },
            IntPtr.Zero);

        return result;
    }

    public WindowInfo? GetForegroundWindow()
    {
        if (!IsSupported)
        {
            return null;
        }

        var handle = GetForegroundWindowNative();
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        var title = ReadTitle(handle);
        return string.IsNullOrWhiteSpace(title)
            ? null
            : new WindowInfo(handle, title, ReadProcessName(handle));
    }

    public Task<string> GetWindowTextAsync(nint handle, CancellationToken cancellationToken = default)
    {
        if (!IsSupported || handle == 0)
        {
            return Task.FromResult(string.Empty);
        }

        // The text lives in the owning process; the call itself is fast enough to stay synchronous
        // and simply fails for windows that hide their content (browsers, for example).
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(ReadTitle((IntPtr)handle));
    }

    private static string ReadTitle(IntPtr handle)
    {
        var length = GetWindowTextLength(handle);
        if (length <= 0)
        {
            return string.Empty;
        }

        var buffer = new StringBuilder(length + 1);
        var copied = GetWindowText(handle, buffer, buffer.Capacity);
        return copied <= 0 ? string.Empty : buffer.ToString();
    }

    private static string? ReadProcessName(IntPtr handle)
    {
        try
        {
            GetWindowThreadProcessId(handle, out var processId);
            if (processId == 0)
            {
                return null;
            }

            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            // The owning process went away between enumeration and lookup; the title still helps.
            return null;
        }
    }

    private delegate bool EnumWindowsProc(IntPtr handle, IntPtr parameter);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr handle);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowTextLength(IntPtr handle);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowText(IntPtr handle, StringBuilder text, int maxCount);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);

    [DllImport("user32.dll", SetLastError = true, EntryPoint = "GetForegroundWindow")]
    private static extern IntPtr GetForegroundWindowNative();
}
