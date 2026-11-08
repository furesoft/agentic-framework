using System;
using System.Threading;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Tells the running request whether the model that answers it can read images.
/// </summary>
/// <remarks>
/// The DI registered <c>supportsVision</c> callback can only look at the model of the active
/// profile, but a session may answer with a different model. Tools therefore ask this scope first;
/// it is set per request from the model that really answers. Without a scope the question cannot be
/// answered here and callers fall back to their own source.
/// </remarks>
public static class ModelVisionScope
{
    private static readonly AsyncLocal<bool?> CurrentValue = new();

    /// <summary>Vision capability of the answering model, or <see langword="null"/> outside a request.</summary>
    public static bool? Current => CurrentValue.Value;

    /// <summary>Makes the capability of the answering model visible to the tools of this request.</summary>
    /// <param name="supportsVision">Whether the answering model can read images.</param>
    /// <returns>A scope that restores the previous value when it is disposed.</returns>
    public static IDisposable Begin(bool supportsVision)
    {
        var previous = CurrentValue.Value;
        CurrentValue.Value = supportsVision;
        return new Scope(previous);
    }

    private sealed class Scope(bool? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentValue.Value = previous;
        }
    }
}
