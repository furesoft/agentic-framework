using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Reads text out loud with the speech synthesis of the host.
/// </summary>
/// <remarks>
/// Split from <see cref="ISpeechAudioFileService"/> for the same reason <see cref="IOcrService"/> is
/// split from the plugin: rendering a file for a chat partner and playing audio on the device of the
/// user are different capabilities. The core ships a no-op, so a headless host (tests, the Telegram
/// bridge) simply reports "not available" instead of throwing.
/// <para>
/// Every implementation has to cope with a machine that has no voice installed: <see cref="IsAvailable"/>
/// answers <see langword="false"/> and the callers hide the speak buttons instead of failing.
/// </para>
/// </remarks>
public interface ISpeechSynthesisService
{
    /// <summary>
    /// Gets a value indicating whether at least one voice is usable right now.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>Lists the voices of the host, best match for the system language first.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The installed voices; empty when the host cannot speak.</returns>
    Task<IReadOnlyList<SpeechVoice>> GetVoicesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Speaks one text and returns when the playback ended.
    /// </summary>
    /// <remarks>
    /// A running utterance is stopped first, so two answers never talk over each other. The method
    /// does not block the caller's thread: implementations play in the background and only the
    /// returned task waits. An empty text returns immediately.
    /// </remarks>
    /// <param name="text">Text to speak. Markdown has to be prepared by the caller.</param>
    /// <param name="options">Voice, rate and volume, or <see langword="null"/> for the defaults.</param>
    /// <param name="cancellationToken">Cancellation token; cancelling stops the playback.</param>
    /// <returns>A task that completes when the utterance ended or was stopped.</returns>
    Task SpeakAsync(
        string text,
        SpeechSynthesisOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>Stops the running utterance immediately; does nothing when nothing is spoken.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task StopAsync();
}
