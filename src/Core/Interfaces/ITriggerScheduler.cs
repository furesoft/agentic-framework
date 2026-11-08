using System;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Watches the configured triggers and runs them. Lives off the UI thread and survives a closed
/// main window, because every result is delivered through notifications.
/// </summary>
public interface ITriggerScheduler
{
    /// <summary>Gets a value indicating whether the scheduler loop is active.</summary>
    bool IsRunning { get; }

    /// <summary>Starts the scheduler loop. Calling it twice has no effect.</summary>
    void Start();

    /// <summary>Stops the scheduler loop and releases file watchers and listeners.</summary>
    Task StopAsync();

    /// <summary>
    /// Runs every enabled <see cref="TriggerKind.Shutdown"/> trigger. Called once while the
    /// application shuts down, before <see cref="StopAsync"/>; the total time is bounded so a slow
    /// agent cannot keep the process alive.
    /// </summary>
    /// <param name="cancellationToken">Cancels the remaining runs.</param>
    Task RunShutdownTriggersAsync(CancellationToken cancellationToken = default);

    /// <summary>Re-reads the triggers from the settings; takes effect immediately.</summary>
    void Reload();

    /// <summary>Runs a trigger immediately, regardless of its schedule.</summary>
    /// <param name="triggerId">Identifier of the trigger.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    /// <returns>The log entry, or <see langword="null"/> when the trigger does not exist.</returns>
    Task<TriggerRunRecord?> RunNowAsync(string triggerId, CancellationToken cancellationToken = default);
}
