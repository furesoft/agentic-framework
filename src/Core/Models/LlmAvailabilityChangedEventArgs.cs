using System;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Carries the outcome of a reachability check to every subscriber of
/// <c>ILlmAvailabilityService.AvailabilityChanged</c>.
/// </summary>
public sealed class LlmAvailabilityChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="LlmAvailabilityChangedEventArgs"/> class.</summary>
    /// <param name="result">The result of the finished check.</param>
    public LlmAvailabilityChangedEventArgs(LlmConnectionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Result = result;
    }

    /// <summary>Gets the result of the finished check.</summary>
    public LlmConnectionResult Result { get; }
}
