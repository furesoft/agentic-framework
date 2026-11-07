using System;
using System.Runtime.InteropServices;
using System.Threading;
using Avalonia.Threading;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Registers a system-wide keyboard shortcut and reports it on the UI thread.
/// </summary>
/// <remarks>
/// Windows only: it wraps <c>user32!RegisterHotKey</c>. Callers must check
/// <see cref="OperatingSystem.IsWindows"/> first.
/// <para>
/// A hotkey belongs to the thread that registers it, so registration and message loop have to
/// live on the same dedicated thread. Registering without a window handle (<see cref="IntPtr.Zero"/>)
/// delivers <c>WM_HOTKEY</c> as a thread message, which avoids creating a window and avoids
/// depending on platform-specific Avalonia internals.
/// </para>
/// </remarks>
public sealed class GlobalHotkey : IDisposable
{
    private const int HotkeyId = 0x0A57;

    private const uint ModAlt = 0x0001;

    // Suppresses the repeat notifications Windows would otherwise send while the key is held.
    private const uint ModNoRepeat = 0x4000;

    private const uint VirtualKeySpace = 0x20;

    private const uint WmHotkey = 0x0312;
    private const uint WmQuit = 0x0012;

    private readonly Action _onPressed;
    private readonly ManualResetEventSlim _started = new(false);
    private readonly object _sync = new();

    private Thread? _thread;
    private uint _threadId;
    private bool _isDisposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="GlobalHotkey"/> class.
    /// </summary>
    /// <param name="onPressed">The action to run when the shortcut is pressed.</param>
    public GlobalHotkey(Action onPressed)
    {
        ArgumentNullException.ThrowIfNull(onPressed);
        _onPressed = onPressed;
    }

    /// <summary>Gets the Win32 error code of a failed registration (0 when it succeeded).</summary>
    public int LastError { get; private set; }

    /// <summary>
    /// Starts the message loop and registers the shortcut.
    /// </summary>
    /// <returns><see langword="true"/> when the shortcut is now owned by this instance.</returns>
    public bool TryStart()
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (_thread is not null)
            {
                return LastError == 0;
            }

            _thread = new Thread(Run)
            {
                IsBackground = true,
                Name = "GlobalHotkey",
            };

            _thread.Start();
        }

        // Registration happens on the new thread, so the result has to be awaited.
        return _started.Wait(TimeSpan.FromSeconds(5)) && LastError == 0;
    }

    /// <summary>Stops the message loop and releases the shortcut.</summary>
    public void Dispose()
    {
        Thread? thread;

        lock (_sync)
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            thread = _thread;
            _thread = null;
        }

        if (thread is not null && _threadId != 0)
        {
            // Ends the loop, which is where the hotkey gets unregistered on its owning thread.
            _ = PostThreadMessage(_threadId, WmQuit, IntPtr.Zero, IntPtr.Zero);
            _ = thread.Join(TimeSpan.FromSeconds(2));
        }

        _started.Dispose();
    }

    private void Run()
    {
        _threadId = GetCurrentThreadId();

        if (!RegisterHotKey(IntPtr.Zero, HotkeyId, ModAlt | ModNoRepeat, VirtualKeySpace))
        {
            LastError = Marshal.GetLastWin32Error();
            _started.Set();
            return;
        }

        _started.Set();

        while (GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
        {
            if (message.Kind == WmHotkey && message.WParam.ToInt64() == HotkeyId)
            {
                // The shortcut is a UI feature, so the handler runs on the dispatcher thread.
                Dispatcher.UIThread.Post(_onPressed);
            }
        }

        _ = UnregisterHotKey(IntPtr.Zero, HotkeyId);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetMessage(out NativeMessage lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMessage
    {
        public IntPtr Hwnd;
        public uint Kind;
        public IntPtr WParam;
        public IntPtr LParam;
        public uint Time;
        public int PointX;
        public int PointY;
    }
}
