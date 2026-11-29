using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Captures monitors and single windows through the Win32 GDI API and hands the result back as PNG.
/// The image is scaled down to <c>maxEdge</c> before encoding, because a raw 4K screenshot would
/// cost the model a fortune in vision tokens.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32ScreenCaptureService : IScreenCaptureService
{
    private const int SrcCopy = 0x00CC0020;
    private const int PwRenderFullContent = 2;

    // Raw pixels plus the size they belong to; the buffer itself cannot carry the dimensions.
    private readonly record struct Capture(byte[] Pixels, int Width, int Height);

    public bool IsSupported => OperatingSystem.IsWindows();

    public async Task<byte[]?> CaptureMonitorAsync(int monitorIndex, int maxEdge, CancellationToken cancellationToken = default)
    {
        if (!IsSupported)
        {
            return null;
        }

        var monitors = GetMonitorRects();
        if (monitors.Count == 0)
        {
            return null;
        }

        // Out of range falls back to the primary monitor instead of failing the whole call.
        var index = monitorIndex >= 0 && monitorIndex < monitors.Count ? monitorIndex : 0;
        var monitor = monitors[index];

        var image = CaptureRect(IntPtr.Zero, monitor.Left, monitor.Top, monitor.Width, monitor.Height);
        if (image is null)
        {
            return null;
        }

        return await EncodeAsync(image.Value, maxEdge, cancellationToken).ConfigureAwait(false);
    }

    public async Task<byte[]?> CaptureWindowAsync(nint handle, int maxEdge, CancellationToken cancellationToken = default)
    {
        if (!IsSupported || handle == 0)
        {
            return null;
        }

        if (!GetWindowRect((IntPtr)handle, out var rect))
        {
            return null;
        }

        var width = rect.Right - rect.Left;
        var height = rect.Bottom - rect.Top;
        if (width <= 0 || height <= 0 || IsIconic((IntPtr)handle))
        {
            // A minimized window has no surface worth capturing.
            return null;
        }

        var image = CaptureWindowSurface((IntPtr)handle, width, height);
        if (image is null)
        {
            return null;
        }

        return await EncodeAsync(image.Value, maxEdge, cancellationToken).ConfigureAwait(false);
    }

    private static Capture? CaptureWindowSurface(IntPtr handle, int width, int height)
    {
        var screenDc = GetDC(IntPtr.Zero);
        var memoryDc = CreateCompatibleDC(screenDc);
        var bitmap = CreateCompatibleBitmap(screenDc, width, height);
        var previous = SelectObject(memoryDc, bitmap);

        try
        {
            // PrintWindow asks the window itself to paint, which also works for windows that are
            // covered by others. Not every window honours it, so a failed call is retried with a
            // plain block transfer from the window device context.
            var painted = PrintWindow(handle, memoryDc, PwRenderFullContent);
            if (!painted)
            {
                var windowDc = GetWindowDC(handle);
                try
                {
                    BitBlt(memoryDc, 0, 0, width, height, windowDc, 0, 0, SrcCopy);
                }
                finally
                {
                    ReleaseDC(handle, windowDc);
                }
            }

            return ReadPixels(memoryDc, bitmap, width, height);
        }
        finally
        {
            SelectObject(memoryDc, previous);
            DeleteObject(bitmap);
            DeleteDC(memoryDc);
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    private static Capture? CaptureRect(IntPtr handle, int sourceX, int sourceY, int width, int height)
    {
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        var screenDc = handle == IntPtr.Zero ? GetDC(IntPtr.Zero) : GetWindowDC(handle);
        var memoryDc = CreateCompatibleDC(screenDc);
        var bitmap = CreateCompatibleBitmap(screenDc, width, height);
        var previous = SelectObject(memoryDc, bitmap);

        try
        {
            var blitX = handle == IntPtr.Zero ? sourceX : 0;
            var blitY = handle == IntPtr.Zero ? sourceY : 0;
            if (!BitBlt(memoryDc, 0, 0, width, height, screenDc, blitX, blitY, SrcCopy))
            {
                return null;
            }

            return ReadPixels(memoryDc, bitmap, width, height);
        }
        finally
        {
            SelectObject(memoryDc, previous);
            DeleteObject(bitmap);
            DeleteDC(memoryDc);
            ReleaseDC(handle == IntPtr.Zero ? IntPtr.Zero : handle, screenDc);
        }
    }

    private static Capture? ReadPixels(IntPtr memoryDc, IntPtr bitmap, int width, int height)
    {
        var header = new BitmapInfoHeader
        {
            Size = Marshal.SizeOf<BitmapInfoHeader>(),
            Width = width,

            // A negative height asks for a top down bitmap, which matches the row order of the
            // Avalonia pixel buffer and spares the flip.
            Height = -height,
            Planes = 1,
            BitCount = 32,
            Compression = 0,
        };

        var info = new BitmapInfo { Header = header };
        var pixels = new byte[width * height * 4];
        var copied = GetDIBits(memoryDc, bitmap, 0, (uint)height, pixels, ref info, 0);
        return copied == 0 ? null : new Capture(pixels, width, height);
    }

    private static Task<byte[]?> EncodeAsync(Capture capture, int maxEdge, CancellationToken cancellationToken)
    {
        // Bitmap creation needs the platform render interface, so the encode runs on the UI thread.
        return Dispatcher.UIThread.InvokeAsync(() => Encode(capture, maxEdge), DispatcherPriority.Normal, cancellationToken)
            .GetTask();
    }

    private static byte[]? Encode(Capture capture, int maxEdge)
    {
        var pixels = capture.Pixels;
        var width = capture.Width;
        var height = capture.Height;
        if (width <= 0 || height <= 0)
        {
            return null;
        }

        using var source = new WriteableBitmap(
            new PixelSize(width, height),
            new Vector(96, 96),
            PixelFormat.Bgra8888,
            AlphaFormat.Opaque);

        using (var buffer = source.Lock())
        {
            var rowBytes = width * 4;
            for (var y = 0; y < height; y++)
            {
                Marshal.Copy(pixels, y * rowBytes, IntPtr.Add(buffer.Address, y * buffer.RowBytes), rowBytes);
            }
        }

        using var stream = new MemoryStream();
        if (maxEdge <= 0 || (width <= maxEdge && height <= maxEdge))
        {
            source.Save(stream, PngBitmapEncoderOptions.Default);
            return stream.ToArray();
        }

        var scale = (double)maxEdge / Math.Max(width, height);
        var targetWidth = Math.Max(1, (int)Math.Round(width * scale));
        var targetHeight = Math.Max(1, (int)Math.Round(height * scale));

        using var scaled = new RenderTargetBitmap(new PixelSize(targetWidth, targetHeight), new Vector(96, 96));
        using (var context = scaled.CreateDrawingContext())
        {
            context.DrawImage(source, new Rect(0, 0, width, height), new Rect(0, 0, targetWidth, targetHeight));
        }

        scaled.Save(stream, PngBitmapEncoderOptions.Default);
        return stream.ToArray();
    }

    private static List<(int Left, int Top, int Width, int Height)> GetMonitorRects()
    {
        var rects = new List<(int Left, int Top, int Width, int Height)>();

        EnumDisplayMonitors(
            IntPtr.Zero,
            IntPtr.Zero,
            (monitor, _, _, _) =>
            {
                var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                if (GetMonitorInfo(monitor, ref info))
                {
                    rects.Add((
                        info.Monitor.Left,
                        info.Monitor.Top,
                        info.Monitor.Right - info.Monitor.Left,
                        info.Monitor.Bottom - info.Monitor.Top));
                }

                return true;
            },
            IntPtr.Zero);

        return rects;
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr deviceContext, IntPtr rect, IntPtr data);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr deviceContext, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetDC(IntPtr handle);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetWindowDC(IntPtr handle);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int ReleaseDC(IntPtr handle, IntPtr deviceContext);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr handle, out NativeRect rect);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr handle);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PrintWindow(IntPtr handle, IntPtr deviceContext, uint flags);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr deviceContext);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr deviceContext, int width, int height);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr SelectObject(IntPtr deviceContext, IntPtr gdiObject);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr gdiObject);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(IntPtr deviceContext);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BitBlt(
        IntPtr destination, int x, int y, int width, int height, IntPtr source, int sourceX, int sourceY, int rasterOperation);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern int GetDIBits(
        IntPtr deviceContext, IntPtr bitmap, uint start, uint lines, byte[] bits, ref BitmapInfo info, uint usage);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public int Size;
        public int Width;
        public int Height;
        public short Planes;
        public short BitCount;
        public int Compression;
        public int SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public int ColorsUsed;
        public int ColorsImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public BitmapInfoHeader Header;
        public int Colors;
    }
}
