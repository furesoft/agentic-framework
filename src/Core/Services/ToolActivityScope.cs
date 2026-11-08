using System;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Carries the tool-call events of the running request to the host that started it.
/// </summary>
/// <remarks>
/// An <see cref="AsyncLocal{T}"/> for the same reason the images and the approval mode travel this
/// way: the plugins live on one shared kernel while several requests (chat, trigger, Telegram) run
/// at the same time and must not report each other's calls. Outside a request nothing is reported.
/// <para>
/// The sink is a callback instead of a collection because the host wants to show a call while it
/// runs — a collection would only be readable after the answer was complete.
/// </para>
/// </remarks>
public static class ToolActivityScope
{
    private static readonly AsyncLocal<Action<ToolActivity>?> CurrentSink = new();

    /// <summary>Gets the sink of the logical call context, or <see langword="null"/> outside a request.</summary>
    public static Action<ToolActivity>? Current => CurrentSink.Value;

    /// <summary>
    /// Makes <paramref name="observer"/> the sink of every kernel call started inside the returned
    /// scope. Nesting restores the previous sink.
    /// </summary>
    /// <param name="observer">Receives every tool event of this request, or <see langword="null"/> to disable reporting.</param>
    /// <returns>The scope that ends the registration.</returns>
    public static IDisposable Begin(Action<ToolActivity>? observer)
    {
        var previous = CurrentSink.Value;
        CurrentSink.Value = observer;

        return new Scope(previous);
    }

    /// <summary>Reports a single event to the current sink, ignoring a missing one.</summary>
    /// <param name="activity">The event to report.</param>
    /// <returns><see langword="true"/> when a sink received the event.</returns>
    public static bool Report(ToolActivity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        var sink = CurrentSink.Value;

        if (sink is null)
        {
            return false;
        }

        sink(activity);
        return true;
    }

    private sealed class Scope(Action<ToolActivity>? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentSink.Value = previous;
        }
    }
}
