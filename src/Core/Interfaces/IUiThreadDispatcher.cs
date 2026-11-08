using System;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Runs work on the thread that owns the user interface, so services in the core layer can reach
/// APIs that only the windowing system may touch (clipboard, windows, screen).
/// </summary>
/// <remarks>
/// The core layer must not depend on a UI framework, so the app layer provides the implementation.
/// Hosts without a UI keep <see cref="AvaloniaAgentWorkspace.Core.Services.ImmediateUiThreadDispatcher"/>, which runs the work
/// inline: there is no other thread to switch to.
/// </remarks>
public interface IUiThreadDispatcher
{
    /// <summary>Runs <paramref name="action"/> on the UI thread and waits for its completion.</summary>
    /// <param name="action">Work to run.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task InvokeAsync(Func<Task> action, CancellationToken cancellationToken = default);

    /// <summary>Runs <paramref name="action"/> on the UI thread and returns its result.</summary>
    /// <typeparam name="T">Type of the result.</typeparam>
    /// <param name="action">Work to run.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task carrying the result of <paramref name="action"/>.</returns>
    Task<T> InvokeAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default);
}
