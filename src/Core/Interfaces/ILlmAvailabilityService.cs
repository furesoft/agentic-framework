using System;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Keeps the last known reachability of the configured LLM service and notifies the UI whenever it
/// changes. The chat page depends on this so it can disable itself instead of failing on the first
/// message.
/// </summary>
public interface ILlmAvailabilityService
{
    /// <summary>
    /// Gets the result of the last finished check, or <see langword="null"/> while no check has run.
    /// </summary>
    LlmConnectionResult? LastResult { get; }

    /// <summary>
    /// Gets a value indicating whether the configured service may be used. Before the first check
    /// this is <see langword="true"/>: an unchecked service is treated as usable so a slow or failed
    /// probe never blocks a working setup.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>Gets a value indicating whether a check is currently running.</summary>
    bool IsChecking { get; }

    /// <summary>Raised after every finished check, including repeated ones with the same outcome.</summary>
    event EventHandler<LlmAvailabilityChangedEventArgs>? AvailabilityChanged;

    /// <summary>Runs a check and publishes the outcome.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
