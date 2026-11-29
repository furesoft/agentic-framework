using System;
using System.ClientModel;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Microsoft.Extensions.AI;
using OpenAI;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Creates embeddings through the active model provider. Any OpenAI-compatible endpoint that serves
/// an embedding model works, which keeps local providers (LM Studio, Ollama) first class citizens
/// and avoids a second network configuration.
/// </summary>
public sealed class ProviderEmbeddingService : IEmbeddingService, IDisposable
{
    /// <summary>Number of texts sent per request; local servers handle small batches best.</summary>
    public const int BatchSize = 16;

    private readonly IModelProviderCatalog _providers;
    private readonly IAppSettingsService _settings;
    private readonly HttpClient? _httpClient;
    private readonly bool _ownsHttpClient;

    /// <summary>Creates the service.</summary>
    /// <param name="providers">Source of the endpoint and the key.</param>
    /// <param name="settings">Source of the configured embedding model.</param>
    /// <param name="httpClient">Optional client; a private one is created when it is missing.</param>
    public ProviderEmbeddingService(
        IModelProviderCatalog providers,
        IAppSettingsService settings,
        HttpClient? httpClient = null)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(settings);

        _providers = providers;
        _settings = settings;
        _httpClient = httpClient;
        _ownsHttpClient = httpClient is null;
    }

    /// <inheritdoc />
    public bool IsAvailable => !string.IsNullOrWhiteSpace(ModelId)
                               && !string.IsNullOrWhiteSpace(_providers.ActiveProfile.Endpoint);

    /// <inheritdoc />
    public string? ModelId
    {
        get
        {
            var configured = _settings.Current.EmbeddingModel;
            return string.IsNullOrWhiteSpace(configured) ? null : configured.Trim();
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<float[]>> CreateEmbeddingsAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(texts);

        if (texts.Count == 0)
        {
            return [];
        }

        var generator = CreateGenerator();

        var vectors = new List<float[]>(texts.Count);

        for (var offset = 0; offset < texts.Count; offset += BatchSize)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var batch = new List<string>();
            for (var index = offset; index < Math.Min(offset + BatchSize, texts.Count); index++)
            {
                batch.Add(texts[index]);
            }

            var result = await generator
                .GenerateAsync(batch, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            foreach (var embedding in result)
            {
                vectors.Add([.. embedding.Vector.ToArray()]);
            }
        }

        return vectors;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient?.Dispose();
        }
    }

    /// <summary>
    /// Builds the embedding generator for the current provider profile. The connector offers no
    /// custom-endpoint overload for the generator, so the OpenAI client is created here and wrapped
    /// by <c>AsIEmbeddingGenerator</c>; that path is the supported one and avoids the obsolete
    /// <c>OpenAITextEmbeddingGenerationService</c> on a warnings-as-errors build.
    /// </summary>
    /// <returns>A generator bound to the configured model and endpoint.</returns>
    private IEmbeddingGenerator<string, Embedding<float>> CreateGenerator()
    {
        var model = ModelId
            ?? throw new InvalidOperationException("No embedding model is configured.");

        var profile = _providers.ActiveProfile;
        if (string.IsNullOrWhiteSpace(profile.Endpoint))
        {
            throw new InvalidOperationException("The active model provider has no endpoint.");
        }

        var options = new OpenAIClientOptions
        {
            Endpoint = new Uri(profile.Endpoint, UriKind.Absolute),
        };

        var credential = new ApiKeyCredential(
            string.IsNullOrWhiteSpace(profile.ApiKey) ? "unused" : profile.ApiKey);

        var client = new OpenAIClient(credential, options);

        return client.GetEmbeddingClient(model).AsIEmbeddingGenerator();
    }
}