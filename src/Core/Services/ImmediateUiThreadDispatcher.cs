using System;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Dispatcher for hosts without a user interface: the work runs on the calling thread, because
/// there is no other thread that could own the UI.
/// </summary>
public sealed class ImmediateUiThreadDispatcher : IUiThreadDispatcher
{
    /// <inheritdoc />
    public Task InvokeAsync(Func<Task> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        cancellationToken.ThrowIfCancellationRequested();
        return action();
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        cancellationToken.ThrowIfCancellationRequested();
        return action();
    }
}
