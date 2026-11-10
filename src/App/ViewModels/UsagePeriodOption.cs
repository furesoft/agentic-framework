using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One entry of the period selector on the cost dashboard: the period and its localized label.
/// </summary>
/// <remarks>
/// A plain value object instead of a bound enum, because the label has to be rebuilt when the
/// language changes while the selection must survive that rebuild.
/// </remarks>
/// <param name="Period">The period the entry selects.</param>
/// <param name="Label">Localized name of the period.</param>
public sealed record UsagePeriodOption(UsagePeriod Period, string Label)
{
    /// <summary>Gets the localized name of the period, which the combo box displays.</summary>
    public override string ToString() => Label;
}
