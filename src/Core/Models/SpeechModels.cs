namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Result of one speech-to-text request.
/// </summary>
/// <param name="IsSuccess"><see langword="true"/> when the service produced a transcript.</param>
/// <param name="Text">The transcript; empty on failure.</param>
/// <param name="FailureReason">Short reason for the log or the status line; never shown raw to a chat partner.</param>
public sealed record SpeechTranscript(bool IsSuccess, string Text, string? FailureReason = null)
{
    /// <summary>Creates a failed result.</summary>
    /// <param name="reason">Short reason.</param>
    /// <returns>A result without text.</returns>
    public static SpeechTranscript Failed(string? reason) => new(false, string.Empty, reason);
}

/// <summary>
/// One rendered audio file, ready to be uploaded.
/// </summary>
/// <param name="Data">Encoded audio bytes.</param>
/// <param name="MimeType">Mime type of the data.</param>
/// <param name="FileName">Proposed file name including the extension.</param>
public sealed record SpeechAudio(byte[] Data, string MimeType, string FileName);
