using System;
using System.Threading;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Carries the sink of the currently running chat stream to the transport layer.
/// </summary>
/// <remarks>
/// The OpenAI connector of Semantic Kernel 1.82 drops the <c>reasoning_content</c> field that
/// thinking models send, so the reasoning cannot be read from the parsed chunks. It is captured in
/// <see cref="ReasoningCaptureHandler"/> instead, which needs to know where to put the fragments.
/// <para>
/// The sink lives in an <see cref="AsyncLocal{T}"/> rather than in a field of the service because
/// two streams can run at the same time (chat and a plugin test), and a shared field would mix
/// their reasoning. The value flows into the handler because the producer sets it before it awaits
/// the connector.
/// </para>
/// </remarks>
public static class ReasoningSinkScope
{
    private static readonly AsyncLocal<Action<string>?> CurrentSink = new();

    /// <summary>Gets the sink of the logical call context, or <see langword="null"/> outside a stream.</summary>
    public static Action<string>? Current => CurrentSink.Value;

    /// <summary>
    /// Makes <paramref name="sink"/> the receiver of reasoning fragments until the returned scope
    /// is disposed. Nesting restores the previous sink.
    /// </summary>
    /// <param name="sink">Receives every reasoning fragment of the streams started inside the scope.</param>
    /// <returns>The scope that ends the registration.</returns>
    public static IDisposable Begin(Action<string> sink)
    {
        ArgumentNullException.ThrowIfNull(sink);

        var previous = CurrentSink.Value;
        CurrentSink.Value = sink;

        return new Scope(previous);
    }

    private sealed class Scope(Action<string>? previous) : IDisposable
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
