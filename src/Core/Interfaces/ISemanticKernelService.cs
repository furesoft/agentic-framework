using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Wraps Semantic Kernel and the configured LLM endpoint (LM Studio).
/// </summary>
public interface ISemanticKernelService
{
    /// <summary>Names of the registered plugins.</summary>
    IReadOnlyList<string> RegisteredPlugins { get; }

    /// <summary>
    /// Gets every function that is currently registered with the kernel, sorted by name. The list is
    /// what the settings page shows so the user can allow a tool permanently without typing names.
    /// </summary>
    IReadOnlyList<ToolCatalogEntry> RegisteredTools { get; }

    /// <summary>Sends the history without streaming and returns the complete answer.</summary>
    /// <param name="history">The conversation so far.</param>
    /// <param name="agent">
    /// Optional agent whose system prompt, model, temperature, token limit and plugin selection
    /// override the global settings for this single request.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="approvalContext">
    /// Optional session context that decides whether a tool call stops and asks the user. Without
    /// it every call runs immediately, which is what hosts without a chat session expect.
    /// </param>
    /// <param name="systemHint">
    /// Optional extra system text of the calling channel (for example the chat-only rules of the
    /// Telegram bridge). It is appended after the global instructions and the agent prompt.
    /// </param>
    /// <param name="todoList">
    /// Optional task list of the calling conversation. While set, the <c>todo_write</c> tool of the
    /// <c>Tasks</c> plugin writes into it; without it the tool reports that there is no list.
    /// </param>
    /// <param name="toolImages">
    /// Optional sink for the images the called tools return (for example a screenshot). Without it
    /// those images only reach the model, exactly as before.
    /// </param>
    /// <param name="toolObserver">
    /// Optional sink that receives a live event for every tool call this request makes, once when
    /// the call starts and once when it ends. Without it the calls stay invisible to the host.
    /// </param>
    Task<string> SendAsync(
        IEnumerable<ChatMessageModel> history,
        AgentConfig? agent = null,
        CancellationToken cancellationToken = default,
        ToolApprovalContext? approvalContext = null,
        string? systemHint = null,
        TodoList? todoList = null,
        ICollection<ToolImage>? toolImages = null,
        Action<ToolActivity>? toolObserver = null);

    /// <summary>
    /// Sends the history as a stream and yields the fragments of the answer, including the separate
    /// reasoning fragments of a thinking model.
    /// </summary>
    /// <param name="history">The conversation so far.</param>
    /// <param name="agent">
    /// Optional agent whose system prompt, model, temperature, token limit and plugin selection
    /// override the global settings for this single request.
    /// </param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <param name="approvalContext">
    /// Optional session context that decides whether a tool call stops and asks the user. Without
    /// it every call runs immediately, which is what hosts without a chat session expect.
    /// </param>
    /// <param name="systemHint">
    /// Optional extra system text of the calling channel (for example the chat-only rules of the
    /// Telegram bridge). It is appended after the global instructions and the agent prompt.
    /// </param>
    /// <param name="todoList">
    /// Optional task list of the calling conversation. While set, the <c>todo_write</c> tool of the
    /// <c>Tasks</c> plugin writes into it; without it the tool reports that there is no list.
    /// </param>
    /// <param name="toolImages">
    /// Optional sink for the images the called tools return (for example a screenshot). Without it
    /// those images only reach the model, exactly as before.
    /// </param>
    /// <param name="toolObserver">
    /// Optional sink that receives a live event for every tool call this request makes, once when
    /// the call starts and once when it ends. Without it the calls stay invisible to the host.
    /// </param>
    /// <returns>
    /// Fragments in arrival order; a fragment carries either answer text or reasoning, never both.
    /// </returns>
    IAsyncEnumerable<ChatStreamFragment> StreamAsync(
        IEnumerable<ChatMessageModel> history,
        AgentConfig? agent = null,
        CancellationToken cancellationToken = default,
        ToolApprovalContext? approvalContext = null,
        string? systemHint = null,
        TodoList? todoList = null,
        ICollection<ToolImage>? toolImages = null,
        Action<ToolActivity>? toolObserver = null);

    /// <summary>Checks whether the configured endpoint is reachable.</summary>
    Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Drops the cached kernel so the next request is built from the current provider profile.
    /// Called after a settings change; a changed provider is detected without it, this just makes
    /// the switch immediate.
    /// </summary>
    void ResetKernel();

    /// <summary>Registers a Semantic Kernel plugin (object instance with <c>[KernelFunction]</c> methods).</summary>
    /// <param name="plugin">Instance whose <c>[KernelFunction]</c> methods become available.</param>
    /// <param name="pluginName">Kernel name; defaults to the type name of the plugin.</param>
    void RegisterPlugin(object plugin, string? pluginName = null);

    /// <summary>
    /// Registers an already built kernel plugin, e.g. the tool set discovered on an MCP server.
    /// A plugin of the same name is replaced.
    /// </summary>
    /// <param name="plugin">Plugin to add to the kernel.</param>
    void RegisterKernelPlugin(KernelPlugin plugin);

    /// <summary>
    /// Removes a plugin from the kernel again, so its functions are no longer offered to the model.
    /// The counterpart of <see cref="RegisterPlugin"/> for unloading a plugin package.
    /// </summary>
    /// <param name="pluginName">Kernel name the plugin was registered under.</param>
    /// <returns><see langword="true"/> when a plugin of that name was registered, otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentException"><paramref name="pluginName"/> is empty.</exception>
    bool UnregisterPlugin(string pluginName);
}
