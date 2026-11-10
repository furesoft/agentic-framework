using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>Outcome of a simulated text input.</summary>
/// <param name="Succeeded">Whether the text was delivered to the target window.</param>
/// <param name="FailureReason">
/// Technical reason, for example a window that refuses to come to the foreground. Meant for the log
/// and as a detail inside a localized sentence, never shown on its own.
/// </param>
public sealed record WindowInputResult(bool Succeeded, string? FailureReason = null)
{
    /// <summary>Creates a successful outcome.</summary>
    /// <returns>The outcome.</returns>
    public static WindowInputResult Success() => new(true);

    /// <summary>Creates a failed outcome.</summary>
    /// <param name="failureReason">Technical reason for the failure.</param>
    /// <returns>The outcome.</returns>
    public static WindowInputResult Failure(string? failureReason) => new(false, failureReason);
}

/// <summary>
/// Types text into another application as if the user had typed it. The most invasive capability of
/// the built-ins: the keystrokes land wherever the focus is, so an implementation must bring the
/// target window to the foreground first and report a failure instead of typing blindly when that
/// does not work.
/// </summary>
public interface IWindowInputService
{
    /// <summary>Gets a value indicating whether the current host can simulate keyboard input.</summary>
    bool IsSupported { get; }

    /// <summary>Brings the window to the foreground and types the given text into it.</summary>
    /// <param name="windowHandle">Native handle of the target window; must not be zero.</param>
    /// <param name="text">The text to type; line breaks become Return keystrokes.</param>
    /// <param name="pressEnter">Whether to send an additional Return keystroke at the end.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The outcome of the attempt; a failure is reported, not thrown.</returns>
    Task<WindowInputResult> SendTextAsync(
        nint windowHandle,
        string text,
        bool pressEnter = false,
        CancellationToken cancellationToken = default);
}
