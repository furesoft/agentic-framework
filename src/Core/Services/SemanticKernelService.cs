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
/// Baut das Semantic-Kernel-Objekt gegen einen OpenAI-kompatiblen lokalen Endpunkt
/// (LM Studio: <c>http://localhost:1234/v1</c>) und führt Chat-Aufrufe aus.
/// Das Kernel wird lazy erzeugt, damit Startzeit und Einstellungen entkoppelt sind.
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
                kernel.Plugins.AddFromObject(plugin, name);
            }
        }
    }

    public async Task<string> SendAsync(IEnumerable<ChatMessageModel> history, CancellationToken cancellationToken = default)
    {
        var chat = BuildChatHistory(history);
        var executionSettings = CreateExecutionSettings();
        var chatService = GetKernel().GetRequiredService<IChatCompletionService>();

        var response = await chatService
            .GetChatMessageContentAsync(chat, executionSettings, GetKernel(), cancellationToken)
            .ConfigureAwait(false);

        return response.Content ?? string.Empty;
    }

    public async IAsyncEnumerable<string> StreamAsync(
        IEnumerable<ChatMessageModel> history,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var chat = BuildChatHistory(history);
        var executionSettings = CreateExecutionSettings();
        var kernel = GetKernel();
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
            _logger?.LogWarning(ex, "Verbindungstest zum LLM-Endpunkt fehlgeschlagen.");
            return false;
        }
    }

    /// <summary>Verwirft das Kernel, damit geänderte Einstellungen beim nächsten Aufruf greifen.</summary>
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

    private OpenAIPromptExecutionSettings CreateExecutionSettings()
    {
        var settings = _settings.Current;

        return new OpenAIPromptExecutionSettings
        {
            Temperature = settings.Temperature,
            FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(autoInvoke: true),
        };
    }

    private static ChatHistory BuildChatHistory(IEnumerable<ChatMessageModel> messages)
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

        return history;
    }
}
