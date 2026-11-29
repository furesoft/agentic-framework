namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>
/// A single validation finding of a workflow.
/// </summary>
/// <param name="Field">Field the finding belongs to (<c>name</c> or <c>steps</c>).</param>
/// <param name="MessageKey">Localization key of the message.</param>
/// <param name="Arguments">Arguments the message template expects.</param>
public sealed record WorkflowIssue(string Field, string MessageKey, object?[] Arguments);