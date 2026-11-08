using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Summarizes a conversation through the kernel. It is a plain one-shot exchange: the whole history
/// plus the instruction as a last user turn, and the answer becomes the new history. No streaming,
/// because the user waits for a single replacement text rather than reading along.
/// </summary>
public sealed class ChatCompactionService : IChatCompactionService
{
    private readonly ISemanticKernelService _kernel;

    /// <summary>Initializes the service.</summary>
    /// <param name="kernel">Kernel used for the summarizing exchange.</param>
    /// <exception cref="ArgumentNullException"><paramref name="kernel"/> is <see langword="null"/>.</exception>
    public ChatCompactionService(ISemanticKernelService kernel)
    {
        ArgumentNullException.ThrowIfNull(kernel);
        _kernel = kernel;
    }

    /// <inheritdoc />
    public async Task<ChatCompactionResult?> CompactAsync(
        IReadOnlyList<ChatMessageModel> history,
        AgentConfig? agent,
        string instruction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(history);

        if (history.Count == 0 || string.IsNullOrWhiteSpace(instruction))
        {
            return null;
        }

        var request = new List<ChatMessageModel>(history.Count + 1);

        foreach (var message in history)
        {
            request.Add(message);
        }

        request.Add(new ChatMessageModel
        {
            Role = ChatRole.User,
            Content = instruction,
        });

        var summary = await _kernel.SendAsync(request, agent, cancellationToken).ConfigureAwait(false);

        return string.IsNullOrWhiteSpace(summary)
            ? null
            : new ChatCompactionResult(summary.Trim(), history.Count);
    }
}
