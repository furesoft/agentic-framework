using System;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Updates;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Keeps the last known update state of the running build and notifies the UI whenever a check
/// finishes. The startup check and the settings page both depend on this so neither needs to know
/// how releases are published.
/// </summary>
public interface IUpdateService
{
    /// <summary>Gets the version of the running build, for display.</summary>
    string CurrentVersion { get; }

    /// <summary>Gets the result of the last finished check, or <see cref="UpdateCheckResult.NotChecked"/>.</summary>
    UpdateCheckResult LastResult { get; }

    /// <summary>Raised after every finished check, including repeated ones with the same outcome.</summary>
    event EventHandler<UpdateStateChangedEventArgs>? StateChanged;

    /// <summary>Runs a check and publishes the outcome.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RefreshAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the release found by the last successful check and restarts the application when
    /// the updater takes over.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The outcome of the install attempt.</returns>
    Task<UpdateApplyResult> InstallAsync(CancellationToken cancellationToken = default);
}
