using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Reads text out of a picture with the optical character recognition of the host.
/// </summary>
/// <remarks>
/// Split from the plugin for the same reasons as <see cref="IScreenCaptureService"/>: the engine is
/// an operating-system component, tests must run without it and a headless host supplies
/// <see cref="Services.NullOcrService"/>. Every caller has to cope with a
/// <see langword="null"/> result, which means "no text found" and never "something broke".
/// </remarks>
public interface IOcrService
{
    /// <summary>Gets a value indicating whether the host can recognize text in pictures.</summary>
    bool IsSupported { get; }

    /// <summary>Recognizes the text of a picture.</summary>
    /// <param name="imageData">Encoded picture, for example PNG or JPEG bytes.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The recognized text, or <see langword="null"/> when the picture holds no readable text or
    /// the host cannot recognize it.
    /// </returns>
    Task<string?> RecognizeAsync(byte[] imageData, CancellationToken cancellationToken = default);
}
