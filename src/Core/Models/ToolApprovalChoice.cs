namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// The answer the user gave to a pending tool call.
/// </summary>
public enum ToolApprovalChoice
{
    /// <summary>The call runs this one time.</summary>
    AllowOnce = 0,

    /// <summary>The call runs and every further call of the same function runs unasked.</summary>
    AllowForSession = 1,

    /// <summary>The call does not run; the model receives a failure result instead.</summary>
    Deny = 2,
}
