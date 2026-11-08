using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using ZXing;
using ZXing.Common;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Decodes QR codes and other two dimensional barcodes from a picture.
/// </summary>
/// <remarks>
/// The pixels come from the imaging component of Windows, which reads every format a phone or a
/// browser produces; the pattern recognition is done by ZXing, the reference decoder of the Java and
/// .NET world. Two details decide whether a real photo works at all:
/// <list type="bullet">
/// <item>the picture is scaled down to <see cref="MaxEdge"/> pixels first - a 12 megapixel photo
/// yields no better result and costs seconds;</item>
/// <item>decoding is retried with <c>TryHarder</c> and on a slightly enlarged copy, because a code
/// printed small or photographed at an angle fails on the first attempt but not on the second.</item>
/// </list>
/// A picture the decoder cannot read is not an error: the result is simply empty.
/// </remarks>
public sealed class WindowsBarcodeService : IBarcodeService
{
    private const int MinBuild = 17763;

    /// <summary>Longest edge that is handed to the decoder; more pixels only cost time.</summary>
    private const int MaxEdge = 1_600;

    private static readonly BarcodeFormat[] Formats =
    [
        BarcodeFormat.QR_CODE,
        BarcodeFormat.DATA_MATRIX,
        BarcodeFormat.AZTEC,
        BarcodeFormat.PDF_417,
    ];

    private readonly Lazy<bool> _supported = new(ProbeSupport);

    /// <inheritdoc />
    public bool IsSupported => _supported.Value;

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> ReadAsync(
        byte[] imageData,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(imageData);

        if (imageData.Length == 0 || !IsSupported)
        {
            return [];
        }

        cancellationToken.ThrowIfCancellationRequested();

        var (pixels, width, height) = await LoadPixelsAsync(imageData, cancellationToken)
            .ConfigureAwait(false);

        if (pixels is null || width <= 0 || height <= 0)
        {
            return [];
        }

        var results = Decode(pixels, width, height);

        if (results.Count == 0)
        {
            // A second attempt with another scaling factor catches codes that were lost to
            // rounding when the photo was scaled down.
            var (second, secondWidth, secondHeight) = await LoadPixelsAsync(
                imageData,
                cancellationToken,
                MaxEdge * 2).ConfigureAwait(false);

            if (second is not null
                && secondWidth > 0
                && secondHeight > 0
                && (secondWidth != width || secondHeight != height))
            {
                results = Decode(second, secondWidth, secondHeight);
            }
        }

        return results;
    }

    /// <summary>Runs the multi format reader over one pixel buffer.</summary>
    /// <param name="pixels">BGRA8 buffer.</param>
    /// <param name="width">Width in pixels.</param>
    /// <param name="height">Height in pixels.</param>
    /// <returns>The distinct payloads the reader found.</returns>
    private static IReadOnlyList<string> Decode(byte[] pixels, int width, int height)
    {
        var source = new RGBLuminanceSource(
            pixels,
            width,
            height,
            RGBLuminanceSource.BitmapFormat.BGRA32);

        var reader = new BarcodeReaderGeneric
        {
            Options = new DecodingOptions
            {
                TryHarder = true,
                PossibleFormats = Formats,
            },
        };

        var found = reader.DecodeMultiple(source);

        if (found is null || found.Length == 0)
        {
            return [];
        }

        return found
            .Select(static result => result.Text)
            .Where(static text => !string.IsNullOrWhiteSpace(text))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Decodes the picture with the imaging component into a BGRA8 buffer.</summary>
    /// <param name="imageData">Encoded picture.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="maxEdge">Longest edge to scale down to.</param>
    /// <returns>The buffer and its size; <see langword="null"/> pixels when the picture is unreadable.</returns>
    private static async Task<(byte[]? Pixels, int Width, int Height)> LoadPixelsAsync(
        byte[] imageData,
        CancellationToken cancellationToken,
        int maxEdge = MaxEdge)
    {
        try
        {
            using var stream = new InMemoryRandomAccessStream();
            using (var writer = new DataWriter(stream))
            {
                writer.WriteBytes(imageData);
                await writer.StoreAsync().AsTask(cancellationToken).ConfigureAwait(false);
                writer.DetachStream();
            }

            stream.Seek(0);

            var decoder = await BitmapDecoder
                .CreateAsync(stream)
                .AsTask(cancellationToken)
                .ConfigureAwait(false);

            var width = (int)decoder.PixelWidth;
            var height = (int)decoder.PixelHeight;

            if (width <= 0 || height <= 0)
            {
                return (null, 0, 0);
            }

            var (scaledWidth, scaledHeight) = Fit(width, height, maxEdge);
            var transform = new BitmapTransform
            {
                ScaledWidth = (uint)scaledWidth,
                ScaledHeight = (uint)scaledHeight,
                InterpolationMode = BitmapInterpolationMode.Fant,
            };

            var data = await decoder
                .GetPixelDataAsync(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Premultiplied,
                    transform,
                    ExifOrientationMode.RespectExifOrientation,
                    ColorManagementMode.DoNotColorManage)
                .AsTask(cancellationToken)
                .ConfigureAwait(false);

            return (data.DetachPixelData(), scaledWidth, scaledHeight);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // An unreadable picture is "no code", not a broken request; the caller reports that.
            return (null, 0, 0);
        }
    }

    private static (int Width, int Height) Fit(int width, int height, int maxEdge)
    {
        var longest = Math.Max(width, height);

        if (longest <= maxEdge)
        {
            return (width, height);
        }

        var factor = (double)maxEdge / longest;

        return (
            Math.Max(1, (int)Math.Round(width * factor)),
            Math.Max(1, (int)Math.Round(height * factor)));
    }

    private static bool ProbeSupport()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, MinBuild))
        {
            return false;
        }

        try
        {
            // Touching the type proves the projection is loaded; a broken one must not throw per
            // picture, so the answer is cached for the process.
            _ = typeof(BitmapDecoder).FullName;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
