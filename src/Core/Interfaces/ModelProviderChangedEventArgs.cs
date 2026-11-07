using System;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Payload of <see cref="IModelProviderCatalog.Changed"/>. Carries the active profile so a
/// subscriber does not have to read it back from the catalog while the event is running.
/// </summary>
public sealed class ModelProviderChangedEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="ModelProviderChangedEventArgs"/> class.</summary>
    /// <param name="activeProfile">The profile that is active after the change.</param>
    public ModelProviderChangedEventArgs(ModelProviderProfile activeProfile)
    {
        ArgumentNullException.ThrowIfNull(activeProfile);

        ActiveProfile = activeProfile;
    }

    /// <summary>Gets the profile that is active after the change.</summary>
    public ModelProviderProfile ActiveProfile { get; }
}
