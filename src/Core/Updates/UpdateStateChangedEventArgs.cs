using System;

namespace AvaloniaAgentWorkspace.Core.Updates;

/// <summary>Payload of <see cref="Interfaces.IUpdateService.StateChanged"/>.</summary>
public sealed class UpdateStateChangedEventArgs(UpdateCheckResult result) : EventArgs
{
    /// <summary>The check result the service just published.</summary>
    public UpdateCheckResult Result { get; } = result;
}
