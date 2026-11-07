using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Builds the Semantic Kernel against an OpenAI-compatible local endpoint
/// (LM Studio: <c>http://localhost:1234/v1</c>) and executes chat calls.
/// The kernel is created lazily so startup time and settings stay decoupled.
/// </summary>
public sealed class SemanticKernelService : ISemanticKernelService
{
    private readonly IAppSettingsService _settings;
    private readonly ILogger<SemanticKernelService>? _logger;
    private readonly List<(string Name, object Plugin)> _plugins = [];
    private readonly Lock _sync = new();

    private Kernel? _kernel;

    public SemanticKernelService(IAppSettingsService settings, ILogger<SemanticKernelService>? logger = null)
    {
        _settings = settings;
        _logger = logger;
    }

    public IReadOnlyList<string> RegisteredPlugins
    {
        get
        {
            lock (_sync)
            {
                return _plugins.Select(static p => p.Name).ToList();
            }
        }
    }

    public void RegisterPlugin(object plugin, string? pluginName = null)
    {
        ArgumentNullException.ThrowIfNull(plugin);

        var name = string.IsNullOrWhiteSpace(pluginName)
            ? plugin.GetType().Name
            : pluginName!;

        lock (_sync)
        {
            _plugins.RemoveAll(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            _plugins.Add((name, plugin));

            if (_kernel is { } kernel)
            {
                // KernelPluginCollection rejects a duplicate name, so an unload/reload cycle has
                // to drop the previous entry before the new one is added.
                RemoveKernelPlugin(kernel, name);
                kernel.Plugins.AddFromObject(plugin, name);
            }
        }
    }

    public bool UnregisterPlugin(string pluginName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pluginName);

        lock (_sync)
        {
            var removed = _plugins.RemoveAll(
                p => string.Equals(p.Name, pluginName, StringComparison.OrdinalIgnoreCase)) > 0;

            if (_kernel is { } kernel && RemoveKernelPlugin(kernel, pluginName))
            {
                removed = true;
            }

            return removed;
        }
    }

    public async Task<string> SendAsync(
        IEnumerable<ChatMessageModel> history,
        AgentConfig? agent = null,
        CancellationToken cancellationToken = default)
    {
        var kernel = GetKernel();
        var chat = BuildChatHistory(history, agent);
        var executionSettings = CreateExecutionSettings(kernel, agent);
        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        var response = await chatService
            .GetChatMessageContentAsync(chat, executionSettings, kernel, cancellationToken)
            .ConfigureAwait(false);

        return response.Content ?? string.Empty;
    }

    public async IAsyncEnumerable<string> StreamAsync(
        IEnumerable<ChatMessageModel> history,
        AgentConfig? agent = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var kernel = GetKernel();
        var chat = BuildChatHistory(history, agent);
        var executionSettings = CreateExecutionSettings(kernel, agent);
        var chatService = kernel.GetRequiredService<IChatCompletionService>();

        await foreach (var chunk in chatService
                           .GetStreamingChatMessageContentsAsync(chat, executionSettings, kernel, cancellationToken)
                           .ConfigureAwait(false))
        {
            if (!string.IsNullOrEmpty(chunk.Content))
            {
                yield return chunk.Content!;
            }
        }
    }

    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var chat = new ChatHistory();
            chat.AddUserMessage("ping");

            var chatService = GetKernel().GetRequiredService<IChatCompletionService>();
            var settings = new OpenAIPromptExecutionSettings { MaxTokens = 8, Temperature = 0 };

            await chatService.GetChatMessageContentAsync(chat, settings, GetKernel(), cancellationToken)
                .ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogWarning(ex, "Connection test against the LLM endpoint failed.");
            return false;
        }
    }

    /// <summary>Discards the kernel so changed settings apply on the next call.</summary>
    public void ResetKernel()
    {
        lock (_sync)
        {
            _kernel = null;
        }
    }

    private Kernel GetKernel()
    {
        lock (_sync)
        {
            if (_kernel is not null)
            {
                return _kernel;
            }

            var settings = _settings.Current;
            var builder = Kernel.CreateBuilder();

            builder.AddOpenAIChatCompletion(
                modelId: settings.LlmModel,
                endpoint: new Uri(settings.LlmEndpoint),
                apiKey: string.IsNullOrWhiteSpace(settings.LlmApiKey) ? "lm-studio" : settings.LlmApiKey);

            var kernel = builder.Build();

            foreach (var (name, plugin) in _plugins)
            {
                kernel.Plugins.AddFromObject(plugin, name);
            }

            _kernel = kernel;
            return kernel;
        }
    }

    /// <summary>
    /// Removes the plugin registered under <paramref name="name"/> from the kernel. The collection
    /// only removes by instance, so the plugin is looked up by name first.
    /// </summary>
    private static bool RemoveKernelPlugin(Kernel kernel, string name)
    {
        if (!kernel.Plugins.TryGetPlugin(name, out var existing) || existing is null)
        {
            return false;
        }

        return kernel.Plugins.Remove(existing);
    }

    private OpenAIPromptExecutionSettings CreateExecutionSettings(Kernel kernel, AgentConfig? agent)
    {
        var settings = _settings.Current;

        var executionSettings = new OpenAIPromptExecutionSettings
        {
            Temperature = agent?.Temperature ?? settings.Temperature,
            FunctionChoiceBehavior = CreateFunctionChoiceBehavior(kernel, agent),
        };

        if (agent is not null)
        {
            // An empty model keeps the globally configured one, so a partly filled-in
            // agent still produces a working request.
            if (!string.IsNullOrWhiteSpace(agent.Model))
            {
                executionSettings.ModelId = agent.Model.Trim();
            }

            if (agent.MaxTokens is > 0)
            {
                executionSettings.MaxTokens = agent.MaxTokens;
            }
        }

        return executionSettings;
    }

    /// <summary>
    /// Restricts the automatically invoked plugins to the ones enabled on the agent.
    /// Without an agent, or with an agent that enables none, every registered plugin stays available.
    /// </summary>
    private static FunctionChoiceBehavior CreateFunctionChoiceBehavior(Kernel kernel, AgentConfig? agent)
    {
        if (agent is null || agent.EnabledPlugins.Count == 0)
        {
            return FunctionChoiceBehavior.Auto(autoInvoke: true);
        }

        var enabled = new HashSet<string>(agent.EnabledPlugins, StringComparer.OrdinalIgnoreCase);

        var functions = new List<KernelFunction>();

        foreach (var plugin in kernel.Plugins)
        {
            if (enabled.Contains(plugin.Name))
            {
                functions.AddRange(plugin);
            }
        }

        return functions.Count == 0
            ? FunctionChoiceBehavior.Auto(autoInvoke: true)
            : FunctionChoiceBehavior.Auto(functions, autoInvoke: true);
    }

    private static ChatHistory BuildChatHistory(IEnumerable<ChatMessageModel> messages, AgentConfig? agent)
    {
        var history = new ChatHistory();

        foreach (var message in messages)
        {
            switch (message.Role)
            {
                case ChatRole.System:
                    history.AddSystemMessage(message.Content);
                    break;
                case ChatRole.Assistant:
                    history.AddAssistantMessage(message.Content);
                    break;
                case ChatRole.Tool:
                    history.Add(new ChatMessageContent(AuthorRole.Tool, message.Content));
                    break;
                default:
                    history.AddUserMessage(message.Content);
                    break;
            }
        }

        // The agent's system prompt leads the conversation, but an explicitly supplied
        // system message wins - it carries the user's own framing.
        if (!string.IsNullOrWhiteSpace(agent?.SystemPrompt) &&
            !history.Any(static message => message.Role == AuthorRole.System))
        {
            history.Insert(0, new ChatMessageContent(AuthorRole.System, agent!.SystemPrompt));
        }

        return history;
    }
}
