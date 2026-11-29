using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AvaloniaAgentWorkspace.Core.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SubagentRunStatus
{
    Pending,
    Running,
    Succeeded,
    Failed,
    Cancelled,
}

public sealed record SubagentDescriptor(
    string Id,
    string Name,
    string? Description,
    int SortOrder = 0);

public sealed record SubagentRequest(
    AgentConfig Caller,
    string SubagentId,
    string Task,
    int Depth,
    string? ParentMessage,
    ToolApprovalContext? ApprovalContext = null);

public sealed record SubagentResult(
    string EndText,
    string Summary,
    SubagentRunStatus Status,
    TimeSpan Duration,
    IReadOnlyList<ToolActivity> ToolCalls,
    ChatTokenUsage? TokenUsage);

public sealed record SubagentRunRecord(
    string Id,
    string? ParentId,
    int Depth,
    string AgentId,
    string AgentName,
    string Task,
    SubagentRunStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    TimeSpan Duration,
    IReadOnlyList<ToolActivity> ToolCalls,
    ChatTokenUsage? TokenUsage,
    string? Result);

public sealed record SubagentRunUpdate(
    string Id,
    SubagentRunStatus Status,
    TimeSpan Duration,
    IReadOnlyList<ToolActivity> ToolCalls,
    ChatTokenUsage? TokenUsage,
    string? Result);
