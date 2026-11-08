using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Turns a voice message into text.
/// </summary>
/// <remarks>
/// The interface exists in the core without an implementation that talks to a specific engine: the
/// registered default answers "not configured", and a host may replace it. The Telegram channel
/// therefore has to work with the plain failure case, which is why a voice message without a
/// configured service is reported as such instead of being silently dropped.
/// </remarks>
public interface ISpeechRecognitionService
{
    /// <summary>Gets a value indicating whether a transcription endpoint and key are configured.</summary>
    bool IsConfigured { get; }

    /// <summary>Transcribes one audio file.</summary>
    /// <param name="audio">Audio content; the stream is not disposed.</param>
    /// <param name="fileName">File name including the extension, used for the upload.</param>
    /// <param name="language">Optional language hint such as <c>de</c>.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The transcript or a failure.</returns>
    Task<SpeechTranscript> TranscribeAsync(
        Stream audio,
        string fileName,
        string? language = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Renders text into an audio file.
/// </summary>
/// <remarks>
/// Playback inside the application needs a device, which a chat message does not: the channel needs
/// bytes it can upload. The two capabilities are separate interfaces for exactly that reason - a
/// host may support one without the other, and the channel falls back to text when this one is not
/// available.
/// </remarks>
public interface ISpeechAudioFileService
{
    /// <summary>Gets a value indicating whether the service can render audio right now.</summary>
    bool IsAvailable { get; }

    /// <summary>Renders text into an audio file.</summary>
    /// <param name="text">Text to speak.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The rendered audio, or <see langword="null"/> when rendering is not possible.</returns>
    Task<SpeechAudio?> SynthesizeAsync(string text, CancellationToken cancellationToken = default);
}
