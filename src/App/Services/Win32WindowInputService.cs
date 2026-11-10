using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Types text into another application through <c>SendInput</c> with Unicode key events, which works
/// regardless of the keyboard layout the user has configured.
/// </summary>
/// <remarks>
/// Simulated keystrokes land wherever the focus is, so the window is brought to the foreground first
/// and the foreground window is verified afterwards. If another window still holds the focus the
/// call fails instead of typing into the wrong program - a silent mishap here could destroy the
/// user's work. The text is delivered as <c>KEYEVENTF_UNICODE</c> events, so no keyboard layout has
/// to be emulated; line breaks and tabs are sent as real Return and Tab keystrokes because most
/// applications ignore them as Unicode characters.
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed class Win32WindowInputService : IWindowInputService
{
    private const uint InputKeyboard = 1;
    private const uint KeyEventKeyUp = 0x0002;
    private const uint KeyEventUnicode = 0x0004;
    private const ushort VirtualKeyReturn = 0x0D;
    private const ushort VirtualKeyTab = 0x09;
    private const int ShowWindowRestore = 9;

    /// <summary>
    /// Time the window manager needs after a foreground change before keystrokes reach the new
    /// foreground window. Too short and the first characters go to the previously focused program.
    /// </summary>
    private static readonly TimeSpan FocusDelay = TimeSpan.FromMilliseconds(150);

    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public async Task<WindowInputResult> SendTextAsync(
        nint windowHandle,
        string text,
        bool pressEnter = false,
        CancellationToken cancellationToken = default)
    {
        if (!IsSupported)
        {
            return WindowInputResult.Failure("Simulating keyboard input is only available on Windows.");
        }

        if (windowHandle == 0)
        {
            return WindowInputResult.Failure("No target window was given.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var target = (IntPtr)windowHandle;

        // A minimized window would accept the keys but show nothing, so restore it first.
        if (IsIconic(target))
        {
            ShowWindow(target, ShowWindowRestore);
        }

        SetForegroundWindow(target);

        await Task.Delay(FocusDelay, cancellationToken).ConfigureAwait(false);

        if (GetForegroundWindow() != target)
        {
            return WindowInputResult.Failure("The target window did not come to the foreground.");
        }

        var inputs = BuildInputs(text, pressEnter);

        if (inputs.Count == 0)
        {
            return WindowInputResult.Success();
        }

        var buffer = inputs.ToArray();
        var sent = SendInput((uint)buffer.Length, buffer, Marshal.SizeOf<NativeInput>());

        return sent == (uint)buffer.Length
            ? WindowInputResult.Success()
            : WindowInputResult.Failure(
                $"Only {sent} of {buffer.Length} keyboard events were delivered.");
    }

    /// <summary>Turns the text into key down/up event pairs.</summary>
    private static List<NativeInput> BuildInputs(string text, bool pressEnter)
    {
        var inputs = new List<NativeInput>((text.Length * 2) + (pressEnter ? 2 : 0));

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];

            switch (character)
            {
                // A Windows line break already carries the Return key stroke.
                case '\r':
                    continue;

                case '\n':
                    AddVirtualKey(inputs, VirtualKeyReturn);
                    continue;

                case '\t':
                    AddVirtualKey(inputs, VirtualKeyTab);
                    continue;

                default:
                    AddUnicode(inputs, character);
                    continue;
            }
        }

        if (pressEnter)
        {
            AddVirtualKey(inputs, VirtualKeyReturn);
        }

        return inputs;
    }

    private static void AddVirtualKey(List<NativeInput> inputs, ushort virtualKey)
    {
        inputs.Add(CreateKeyboardInput(virtualKey, 0, 0));
        inputs.Add(CreateKeyboardInput(virtualKey, 0, KeyEventKeyUp));
    }

    private static void AddUnicode(List<NativeInput> inputs, char character)
    {
        // Surrogate pairs are sent as two consecutive events and recombined by the target window.
        inputs.Add(CreateKeyboardInput(0, character, KeyEventUnicode));
        inputs.Add(CreateKeyboardInput(0, character, KeyEventUnicode | KeyEventKeyUp));
    }

    private static NativeInput CreateKeyboardInput(ushort virtualKey, ushort scanCode, uint flags) =>
        new()
        {
            Type = InputKeyboard,
            Data = new NativeInputUnion
            {
                Keyboard = new NativeKeyboardInput
                {
                    VirtualKey = virtualKey,
                    ScanCode = scanCode,
                    Flags = flags,
                },
            },
        };

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeInput
    {
        public uint Type;
        public NativeInputUnion Data;
    }

    // The union must have the size of the largest member (the mouse input), because SendInput
    // validates the struct size it is given.
    [StructLayout(LayoutKind.Explicit)]
    private struct NativeInputUnion
    {
        [FieldOffset(0)]
        public NativeKeyboardInput Keyboard;

        [FieldOffset(0)]
        public NativeMouseInput Mouse;

        [FieldOffset(0)]
        public NativeHardwareInput Hardware;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeKeyboardInput
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMouseInput
    {
        public int X;
        public int Y;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeHardwareInput
    {
        public uint Message;
        public ushort ParameterLow;
        public ushort ParameterHigh;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, [In] NativeInput[] inputs, int size);

    [DllImport("user32.dll", SetLastError = true, EntryPoint = "GetForegroundWindow")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr handle);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr handle, int command);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr handle);
}
