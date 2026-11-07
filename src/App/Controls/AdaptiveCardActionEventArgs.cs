using System;
using AdaptiveCards;

namespace AvaloniaAgentWorkspace.App.Controls;

/// <summary>
/// Describes an adaptive card action that the user triggered inside
/// <see cref="AdaptiveCardView"/>.
/// </summary>
public sealed class AdaptiveCardActionEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="AdaptiveCardActionEventArgs"/> class.</summary>
    /// <param name="action">The action the user triggered.</param>
    public AdaptiveCardActionEventArgs(AdaptiveAction action)
    {
        ArgumentNullException.ThrowIfNull(action);
        Action = action;
    }

    /// <summary>Gets the action the user triggered.</summary>
    public AdaptiveAction Action { get; }

    /// <summary>Gets or sets a value indicating whether the event has been handled.</summary>
    public bool Handled { get; set; }
}
