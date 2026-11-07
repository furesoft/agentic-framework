using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// The fixed facts about a <see cref="ModelProviderKind"/>: which endpoint it usually listens on,
/// whether it needs a key, which placeholder key keeps a local provider happy and which headers it
/// wants for attribution. Keeping this data in one place is what lets the kernel service stay free
/// of provider-specific literals.
/// </summary>
/// <param name="Kind">The provider kind this descriptor describes.</param>
/// <param name="DisplayNameKey">Localization key of the provider name.</param>
/// <param name="DefaultEndpoint">Endpoint a new profile of this kind starts with.</param>
/// <param name="PlaceholderModel">
/// Model name sent while the user has not picked one; Semantic Kernel requires a non-empty id.
/// Empty means the provider cannot answer without an explicit model.
/// </param>
/// <param name="RequiresApiKey">
/// Whether the provider rejects requests without a real key. Local providers accept a placeholder.
/// </param>
/// <param name="PlaceholderApiKey">
/// Value sent when the user configured no key. Local providers accept any non-empty string, the
/// OpenAI connector refuses an empty one.
/// </param>
/// <param name="DefaultHeaders">Headers the provider expects; a profile may add or override them.</param>
/// <param name="IsLocal">Whether the provider normally runs on the same machine.</param>
public sealed record ModelProviderDescriptor(
    ModelProviderKind Kind,
    string DisplayNameKey,
    string DefaultEndpoint,
    string PlaceholderModel,
    bool RequiresApiKey,
    string PlaceholderApiKey,
    IReadOnlyDictionary<string, string> DefaultHeaders,
    bool IsLocal);

/// <summary>
/// Supplies the <see cref="ModelProviderDescriptor"/> for each <see cref="ModelProviderKind"/>.
/// </summary>
public static class ModelProviderDefaults
{
    /// <summary>Endpoint of LM Studio's local server.</summary>
    public const string LmStudioEndpoint = "http://localhost:1234/v1";

    /// <summary>Endpoint of Ollama's OpenAI-compatible route.</summary>
    public const string OllamaEndpoint = "http://localhost:11434/v1";

    /// <summary>Endpoint of the OpenRouter API.</summary>
    public const string OpenRouterEndpoint = "https://openrouter.ai/api/v1";

    private static readonly IReadOnlyDictionary<string, string> OpenRouterHeaders =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // OpenRouter uses these two to attribute traffic to the calling application.
            ["HTTP-Referer"] = "https://github.com/avalonia-agent-workspace",
            ["X-Title"] = "Avalonia Agent Workspace",
        };

    private static readonly IReadOnlyDictionary<string, string> NoHeaders =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    private static readonly ModelProviderDescriptor LmStudio = new(
        ModelProviderKind.LmStudio,
        "Providers.LmStudio.Name",
        LmStudioEndpoint,
        PlaceholderModel: "local-model",
        RequiresApiKey: false,
        PlaceholderApiKey: "lm-studio",
        NoHeaders,
        IsLocal: true);

    private static readonly ModelProviderDescriptor Ollama = new(
        ModelProviderKind.Ollama,
        "Providers.Ollama.Name",
        OllamaEndpoint,
        PlaceholderModel: "local-model",
        RequiresApiKey: false,
        PlaceholderApiKey: "ollama",
        NoHeaders,
        IsLocal: true);

    private static readonly ModelProviderDescriptor OpenRouter = new(
        ModelProviderKind.OpenRouter,
        "Providers.OpenRouter.Name",
        OpenRouterEndpoint,
        // OpenRouter selects the model from the request, so there is no sensible placeholder.
        PlaceholderModel: string.Empty,
        RequiresApiKey: true,
        PlaceholderApiKey: string.Empty,
        OpenRouterHeaders,
        IsLocal: false);

    private static readonly ModelProviderDescriptor OpenAiCompatible = new(
        ModelProviderKind.OpenAiCompatible,
        "Providers.OpenAiCompatible.Name",
        LmStudioEndpoint,
        PlaceholderModel: "local-model",
        RequiresApiKey: false,
        PlaceholderApiKey: "openai-compatible",
        NoHeaders,
        IsLocal: false);

    /// <summary>All kinds in the order the settings page offers them.</summary>
    public static IReadOnlyList<ModelProviderDescriptor> All { get; } =
        [LmStudio, Ollama, OpenRouter, OpenAiCompatible];

    /// <summary>
    /// Turns the configured base address into the address of the model listing route. All
    /// supported providers expose an OpenAI-compatible API below <c>/v1</c>, so
    /// <c>models</c> is appended to the configured path; an endpoint that already names the
    /// route is returned unchanged, so a copied <c>.../v1/models</c> URL still works.
    /// </summary>
    /// <param name="baseUri">Absolute base address of the provider.</param>
    /// <returns>The address of the model listing route.</returns>
    public static Uri BuildModelsUri(Uri baseUri)
    {
        ArgumentNullException.ThrowIfNull(baseUri);

        var path = baseUri.AbsolutePath.TrimEnd('/');

        if (path.EndsWith("/models", StringComparison.OrdinalIgnoreCase))
        {
            return baseUri;
        }

        return new Uri(
            $"{baseUri.GetLeftPart(UriPartial.Path).TrimEnd('/')}/models",
            UriKind.Absolute);
    }

    /// <summary>
    /// Returns the descriptor for a kind. Unknown values (a file edited by hand, a future kind)
    /// fall back to LM Studio instead of throwing.
    /// </summary>
    /// <param name="kind">Kind to describe.</param>
    /// <returns>The matching descriptor.</returns>
    public static ModelProviderDescriptor For(ModelProviderKind kind) => kind switch
    {
        ModelProviderKind.Ollama => Ollama,
        ModelProviderKind.OpenRouter => OpenRouter,
        ModelProviderKind.OpenAiCompatible => OpenAiCompatible,
        _ => LmStudio,
    };
}
