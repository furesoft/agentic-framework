using System;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Carries the approval mode of the running chat request to the tool call filter.
/// </summary>
/// <remarks>
/// An <see cref="AsyncLocal{T}"/> rather than a field of the filter, because the filter is
/// registered once on the kernel while two requests (chat and a plugin test) can run at the same
/// time and must not share their mode.
/// </remarks>
public static class ToolApprovalScope
{
    private static readonly AsyncLocal<ToolApprovalContext?> CurrentContext = new();

    /// <summary>Gets the context of the logical call context, or <see langword="null"/> outside a request.</summary>
    public static ToolApprovalContext? Current => CurrentContext.Value;

    /// <summary>
    /// Makes <paramref name="context"/> the mode of every tool call started inside the returned
    /// scope. Nesting restores the previous context; <see langword="null"/> clears it, so hosts
    /// without a chat session keep approving everything.
    /// </summary>
    /// <param name="context">The session and its approval level, or <see langword="null"/>.</param>
    /// <returns>The scope that ends the registration.</returns>
    public static IDisposable Begin(ToolApprovalContext? context)
    {
        var previous = CurrentContext.Value;
        CurrentContext.Value = context;

        return new Scope(previous);
    }

    private sealed class Scope(ToolApprovalContext? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentContext.Value = previous;
        }
    }
}
