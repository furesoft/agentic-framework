namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// A single validation finding for the delegation settings of an agent.
/// </summary>
/// <param name="Field">
/// Field the finding belongs to, matching the key in <see cref="AgentConfigFieldCatalog"/>.
/// </param>
/// <param name="MessageKey">Localization key of the message.</param>
/// <param name="Arguments">Arguments the message template expects.</param>
public sealed record AgentSubagentIssue(string Field, string MessageKey, object?[] Arguments);