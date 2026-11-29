using System;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>One tool call or top-level subagent run in the chat message's activity timeline.</summary>
public sealed partial class ChatActivityItemViewModel : ObservableObject
{
    /// <summary>Creates a timeline item for a tool call.</summary>
    /// <param name="toolCall">The tool-call view model.</param>
    public ChatActivityItemViewModel(ToolCallViewModel toolCall)
    {
        ArgumentNullException.ThrowIfNull(toolCall);
        ToolCall = toolCall;
    }

    /// <summary>Creates a timeline item for a subagent run.</summary>
    /// <param name="subagentRun">The subagent-run view model.</param>
    /// <param name="isVisible">Whether the run list is currently expanded.</param>
    public ChatActivityItemViewModel(SubagentRunItemViewModel subagentRun, bool isVisible)
    {
        ArgumentNullException.ThrowIfNull(subagentRun);
        SubagentRun = subagentRun;
        _isVisible = isVisible;
    }

    /// <summary>Gets the tool call represented by this item, if any.</summary>
    public ToolCallViewModel? ToolCall { get; }

    /// <summary>Gets the subagent run represented by this item, if any.</summary>
    public SubagentRunItemViewModel? SubagentRun { get; }

    /// <summary>Gets whether this item represents a tool call.</summary>
    public bool IsToolCall => ToolCall is not null;

    /// <summary>Gets whether this item represents a subagent run.</summary>
    public bool IsSubagentRun => SubagentRun is not null;

    /// <summary>Gets or sets whether this timeline entry is visible.</summary>
    [ObservableProperty]
    private bool _isVisible = true;
}
