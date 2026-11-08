using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Result of compacting a conversation: the summary that replaces the history and how many
/// messages it stands for.
/// </summary>
/// <param name="Summary">Answer of the model, already trimmed.</param>
/// <param name="ReplacedMessageCount">Number of messages the summary replaces.</param>
public sealed record ChatCompactionResult(string Summary, int ReplacedMessageCount);

/// <summary>
/// Shrinks a conversation by letting the model summarize it, so a long chat fits into the context
/// window again instead of failing with a truncated prompt.
/// </summary>
public interface IChatCompactionService
{
    /// <summary>
    /// Asks the model for a summary of <paramref name="history"/>.
    /// </summary>
    /// <param name="history">Messages to replace, oldest first.</param>
    /// <param name="agent">Agent whose model does the work; <see langword="null"/> uses the default.</param>
    /// <param name="instruction">
    /// Localized prompt that tells the model how to summarize. It comes from the caller because the
    /// service itself keeps no text.
    /// </param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>
    /// The summary, or <see langword="null"/> when there is nothing to compact or the model returned
    /// nothing usable - the caller then keeps the history as it is instead of losing it.
    /// </returns>
    Task<ChatCompactionResult?> CompactAsync(
        IReadOnlyList<ChatMessageModel> history,
        AgentConfig? agent,
        string instruction,
        CancellationToken cancellationToken = default);
}
