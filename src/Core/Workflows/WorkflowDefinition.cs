using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Workflows;

/// <summary>
/// One step of a workflow pipeline: an agent and the instruction it receives.
/// </summary>
public sealed class WorkflowStep
{
    /// <summary>Gets or sets the stable identifier of the step.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Gets or sets the identifier of the agent that runs the step.</summary>
    public string AgentId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the instruction. <c>{input}</c> is replaced with the workflow input and
    /// <c>{previous}</c> with the result of the step before.
    /// </summary>
    public string Instruction { get; set; } = string.Empty;
}

/// <summary>
/// An ordered pipeline of agents: step one gets the input, every further step gets the previous
/// result. A workflow never branches – it is deliberately a line, not a graph.
/// </summary>
public sealed class WorkflowDefinition
{
    /// <summary>Gets or sets the stable identifier of the workflow.</summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>Gets or sets the display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the optional description.</summary>
    public string? Description { get; set; }

    /// <summary>Gets or sets the steps in execution order.</summary>
    public List<WorkflowStep> Steps { get; set; } = [];
}