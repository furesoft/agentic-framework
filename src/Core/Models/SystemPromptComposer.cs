using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Builds the system messages of a request out of the user's global instructions and the agent's
/// own system prompt.
/// </summary>
/// <remarks>
/// Both texts keep their own message: the global block is the user's framing and applies to every
/// agent, so it must stay visible as such instead of being merged into an agent prompt the user
/// might later edit. Blank texts are dropped so an empty settings field never produces an empty
/// system message.
/// </remarks>
public static class SystemPromptComposer
{
    /// <summary>Separator used when both prompts are reported as one text.</summary>
    public const string Separator = "\n\n";

    /// <summary>
    /// Collects the system messages for one request, global instructions first.
    /// </summary>
    /// <param name="globalInstructions">The user-wide instructions from the settings; may be empty.</param>
    /// <param name="agentPrompt">The system prompt of the acting agent; may be empty.</param>
    /// <param name="hasExplicitSystemMessage">
    /// Whether the conversation already carries a system message written by the caller. In that
    /// case the agent prompt is skipped (it would compete with an explicit framing), while the
    /// global instructions still apply.
    /// </param>
    /// <returns>The texts to send as system messages; empty when nothing applies.</returns>
    public static IReadOnlyList<string> Compose(
        string? globalInstructions,
        string? agentPrompt,
        bool hasExplicitSystemMessage = false)
    {
        var messages = new List<string>(2);

        if (!string.IsNullOrWhiteSpace(globalInstructions))
        {
            messages.Add(globalInstructions.Trim());
        }

        if (!hasExplicitSystemMessage && !string.IsNullOrWhiteSpace(agentPrompt))
        {
            messages.Add(agentPrompt.Trim());
        }

        return messages;
    }

    /// <summary>
    /// Merges the composed messages into a single text, used where only one system message can be
    /// sent.
    /// </summary>
    /// <param name="globalInstructions">The user-wide instructions from the settings; may be empty.</param>
    /// <param name="agentPrompt">The system prompt of the acting agent; may be empty.</param>
    /// <param name="hasExplicitSystemMessage">Whether the conversation already has a system message.</param>
    /// <returns>The merged text; empty when nothing applies.</returns>
    public static string ComposeSingle(
        string? globalInstructions,
        string? agentPrompt,
        bool hasExplicitSystemMessage = false) =>
        string.Join(Separator, Compose(globalInstructions, agentPrompt, hasExplicitSystemMessage));
}
