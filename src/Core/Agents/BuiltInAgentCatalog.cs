using System;
using System.Collections.Generic;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Agents;

/// <summary>
/// The agents that ship with the application. The list is the single source of truth: the agent
/// editor offers every entry for adding, and the first-start seeding creates them all, so a new
/// built-in agent only has to be added here plus its three localization keys.
/// </summary>
public static class BuiltInAgentCatalog
{
    /// <summary>Identifier of the general purpose assistant.</summary>
    public const string GeneralId = "general";

    /// <summary>Identifier of the agent that answers with adaptive cards.</summary>
    public const string AdaptiveCardId = "adaptive-card";

    /// <summary>Identifier of the agent that answers with formatted Markdown.</summary>
    public const string MarkdownId = "markdown";

    /// <summary>Identifier of the meta agent that rewrites prompts.</summary>
    public const string PromptOptimizerId = "prompt-optimizer";

    /// <summary>Gets every built-in agent, in the order the UI presents them.</summary>
    public static IReadOnlyList<BuiltInAgentDefinition> All { get; } =
    [
        new(GeneralId, "AgentEditor.SampleName", "AgentEditor.SampleDescription", "AgentEditor.SamplePrompt"),
        new(AdaptiveCardId, "AgentEditor.CardSampleName", "AgentEditor.CardSampleDescription", "AgentEditor.CardSamplePrompt", 0.5),
        new(MarkdownId, "AgentEditor.MarkdownSampleName", "AgentEditor.MarkdownSampleDescription", "AgentEditor.MarkdownSamplePrompt", 0.5),
        // A rewriting task benefits from little creativity: the optimizer must not invent requirements.
        new(PromptOptimizerId, "AgentEditor.PromptOptimizerName", "AgentEditor.PromptOptimizerDescription", "AgentEditor.PromptOptimizerPrompt", 0.3),
    ];

    /// <summary>Finds a built-in agent by its identifier.</summary>
    /// <param name="id">Identifier to look up; <see langword="null"/> is allowed.</param>
    /// <returns>The matching definition, or <see langword="null"/> when the id is unknown.</returns>
    public static BuiltInAgentDefinition? Find(string? id) =>
        string.IsNullOrWhiteSpace(id)
            ? null
            : All.FirstOrDefault(definition => string.Equals(definition.Id, id, StringComparison.Ordinal));
}
