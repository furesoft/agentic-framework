using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Wraps Semantic Kernel and the configured LLM endpoint (LM Studio).
/// </summary>
public interface ISemanticKernelService
{
    /// <summary>Names of the registered plugins.</summary>
    IReadOnlyList<string> RegisteredPlugins { get; }

    /// <summary>Sends the history without streaming and returns the complete answer.</summary>
    /// <param name="history">The conversation so far.</param>
    /// <param name="agent">
    /// Optional agent whose system prompt, model, temperature, token limit and plugin selection
    /// override the global settings for this single request.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<string> SendAsync(
        IEnumerable<ChatMessageModel> history,
        AgentConfig? agent = null,
        CancellationToken cancellationToken = default);

    /// <summary>Sends the history as a stream and yields text fragments.</summary>
    /// <param name="history">The conversation so far.</param>
    /// <param name="agent">
    /// Optional agent whose system prompt, model, temperature, token limit and plugin selection
    /// override the global settings for this single request.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    IAsyncEnumerable<string> StreamAsync(
        IEnumerable<ChatMessageModel> history,
        AgentConfig? agent = null,
        CancellationToken cancellationToken = default);

    /// <summary>Checks whether the configured endpoint is reachable.</summary>
    Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>Registers a Semantic Kernel plugin (object instance with <c>[KernelFunction]</c> methods).</summary>
    void RegisterPlugin(object plugin, string? pluginName = null);
}
