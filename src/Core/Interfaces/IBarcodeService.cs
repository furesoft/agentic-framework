namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Reads the payload of QR codes and other two dimensional barcodes out of a picture.
/// </summary>
/// <remarks>
/// Split from the plugin for the same reasons as <see cref="IOcrService"/>: a decoder is a package
/// concern, tests must run without one and a headless host supplies
/// <see cref="Services.NullBarcodeService"/>. An empty result means "no code on this picture" and
/// never "something broke" - callers must not treat it as an error.
/// </remarks>
public interface IBarcodeService
{
    /// <summary>Gets a value indicating whether the host is able to decode pictures.</summary>
    bool IsSupported { get; }

    /// <summary>Decodes every barcode the picture holds.</summary>
    /// <param name="imageData">Encoded picture, for example PNG or JPEG bytes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The decoded payloads in the order the decoder found them; empty when there is none.</returns>
    Task<IReadOnlyList<string>> ReadAsync(
        byte[] imageData,
        CancellationToken cancellationToken = default);
}
