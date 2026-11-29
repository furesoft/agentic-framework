namespace AvaloniaAgentWorkspace.Core.Models;

public sealed record AgentConfigChangeRecord(
    string SessionId,
    string ToolName,
    string Field,
    string? OldValue,
    string? NewValue,
    AgentConfigChangeDecision Decision);

public enum AgentConfigChangeDecision
{
    Applied,
    Rejected,
    Invalid
}
