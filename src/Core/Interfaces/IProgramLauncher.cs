using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>Outcome of a start attempt.</summary>
/// <param name="Succeeded">Whether the operating system accepted the start request.</param>
/// <param name="ProcessId">Identifier of the started process, when the shell reported one.</param>
/// <param name="FailureReason">
/// Technical reason reported by the operating system, for example a missing executable. Meant for
/// the log and as a detail inside a localized sentence, never shown on its own.
/// </param>
public sealed record ProgramLaunchResult(
    bool Succeeded,
    int? ProcessId = null,
    string? FailureReason = null)
{
    /// <summary>Creates a successful outcome.</summary>
    /// <param name="processId">Identifier of the started process, when known.</param>
    /// <returns>The outcome.</returns>
    public static ProgramLaunchResult Success(int? processId) => new(true, processId);

    /// <summary>Creates a failed outcome.</summary>
    /// <param name="failureReason">Technical reason reported by the operating system.</param>
    /// <returns>The outcome.</returns>
    public static ProgramLaunchResult Failure(string? failureReason) => new(false, null, failureReason);
}

/// <summary>
/// Starts programs and documents the way the shell does, so the agent can act on "open Notepad"
/// instead of only describing it. Split from the plugin so a headless host can supply an
/// implementation that refuses everything, and so tests need no desktop.
/// </summary>
public interface IProgramLauncher
{
    /// <summary>Gets a value indicating whether the current host can start programs.</summary>
    bool IsSupported { get; }

    /// <summary>Starts a program, a document or a URL.</summary>
    /// <param name="program">
    /// Executable name such as <c>notepad</c>, a full path, or a document/URL the shell should open
    /// with its associated application.
    /// </param>
    /// <param name="arguments">Command line arguments, or <see langword="null"/> for none.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The outcome of the attempt; a failure is reported, not thrown.</returns>
    Task<ProgramLaunchResult> LaunchAsync(
        string program,
        string? arguments = null,
        CancellationToken cancellationToken = default);
}
