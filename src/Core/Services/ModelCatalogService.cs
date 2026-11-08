using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Reads the model listing of a provider over its OpenAI-compatible <c>/models</c> route. LM
/// Studio, Ollama and OpenRouter all answer the same shape (<c>{"data":[{"id":"..."}]}</c>), so a
/// single implementation covers every kind; Ollama's native listing is accepted as a fallback.
/// </summary>
public sealed class ModelCatalogService : IModelCatalogService, IDisposable
{
    /// <summary>
    /// Deadline of one listing request. A local server may have to load its index first, so this
    /// is more generous than the reachability probe, but it still ends: an unresponsive provider
    /// must not keep the settings page spinning.
    /// </summary>
    public static readonly TimeSpan DefaultCatalogTimeout = TimeSpan.FromSeconds(10);

    private readonly IAppSettingsService _settings;
    private readonly IModelProviderCatalog? _providers;
    private readonly ILogger<ModelCatalogService>? _logger;
    private readonly IModelMetadataSource? _metadata;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly TimeSpan _catalogTimeout;

    /// <summary>Initializes a new instance of the <see cref="ModelCatalogService"/> class.</summary>
    /// <param name="settings">Settings used when no provider catalog was supplied.</param>
    /// <param name="httpClient">Client to use; a private instance is created when omitted.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="catalogTimeout">Optional deadline override.</param>
    public ModelCatalogService(
        IAppSettingsService settings,
        HttpClient? httpClient = null,
        ILogger<ModelCatalogService>? logger = null,
        TimeSpan? catalogTimeout = null,
        IModelMetadataSource? metadata = null)
        : this(settings, providers: null, httpClient, logger, catalogTimeout, metadata)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ModelCatalogService"/> class.</summary>
    /// <param name="settings">Settings that carry the provider profiles.</param>
    /// <param name="providers">
    /// Catalog that resolves the profile to query; when omitted, the active profile is taken from
    /// <paramref name="settings"/>.
    /// </param>
    /// <param name="httpClient">Client to use; a private instance is created when omitted.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="catalogTimeout">Optional deadline override.</param>
    /// <param name="metadata">
    /// Snapshot of the public model database; when supplied, its capabilities, token limits and
    /// prices fill in whatever the provider did not report itself.
    /// </param>
    public ModelCatalogService(
        IAppSettingsService settings,
        IModelProviderCatalog? providers,
        HttpClient? httpClient = null,
        ILogger<ModelCatalogService>? logger = null,
        TimeSpan? catalogTimeout = null,
        IModelMetadataSource? metadata = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _providers = providers;
        _logger = logger;
        _metadata = metadata;
        _catalogTimeout = catalogTimeout ?? DefaultCatalogTimeout;

        if (httpClient is null)
        {
            // The deadline comes from the linked token below, so the client must not impose one.
            _httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            _ownsHttpClient = true;
        }
        else
        {
            _httpClient = httpClient;
        }
    }

    /// <inheritdoc />
    public Task<ModelCatalogResult> GetModelsAsync(CancellationToken cancellationToken = default)
        => GetModelsAsync(_providers?.ActiveProfile, cancellationToken);

    /// <inheritdoc />
    public async Task<ModelCatalogResult> GetModelsAsync(
        ModelProviderProfile? profile,
        CancellationToken cancellationToken = default)
    {
        profile ??= _providers?.ActiveProfile ?? _settings.Current.ResolveActiveProvider();

        if (!profile.TryGetEndpointUri(out var baseUri))
        {
            var invalidReason = string.IsNullOrWhiteSpace(profile.Endpoint)
                ? "no endpoint configured"
                : $"endpoint '{profile.Endpoint}' is not an absolute http(s) address";

            _logger?.LogDebug("Model catalog not requested: {Reason}", invalidReason);

            return ModelCatalogResult.Failed(
                LlmConnectionFailureKind.NotReachable,
                detail: invalidReason,
                endpoint: profile.Endpoint);
        }

        var uri = ModelProviderDefaults.BuildModelsUri(baseUri);

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);

        foreach (var (name, value) in profile.GetEffectiveHeaders())
        {
            request.Headers.TryAddWithoutValidation(name, value);
        }

        var apiKey = profile.EffectiveApiKey;

        if (!string.IsNullOrEmpty(apiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_catalogTimeout);

        try
        {
            using var response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseContentRead, timeout.Token)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                var failure = response.StatusCode switch
                {
                    System.Net.HttpStatusCode.Unauthorized
                        or System.Net.HttpStatusCode.Forbidden => LlmConnectionFailureKind.Unauthorized,
                    System.Net.HttpStatusCode.NotFound => LlmConnectionFailureKind.NotFound,
                    _ => LlmConnectionFailureKind.Unexpected,
                };

                _logger?.LogDebug(
                    "Model catalog request failed: HTTP {Status} {Endpoint}",
                    status,
                    uri);

                return ModelCatalogResult.Failed(
                    failure,
                    detail: $"HTTP {status} {response.ReasonPhrase}".TrimEnd(),
                    endpoint: uri.ToString());
            }

            var payload = await response.Content
                .ReadAsStringAsync(timeout.Token)
                .ConfigureAwait(false);

            var models = Enrich(ParseModels(payload));

            _logger?.LogDebug("Model catalog reported {Count} model(s)", models.Count);

            return ModelCatalogResult.Success(models, uri.ToString());
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger?.LogDebug(
                "Model catalog request timed out after {Timeout}",
                _catalogTimeout);

            return ModelCatalogResult.Failed(
                LlmConnectionFailureKind.Timeout,
                detail: $"{_catalogTimeout.TotalSeconds:0.#}s",
                endpoint: uri.ToString());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogDebug(ex, "Model catalog request failed for {Endpoint}", uri);

            return ModelCatalogResult.Failed(
                LlmConnectionFailureKind.NotReachable,
                detail: ex.Message,
                endpoint: uri.ToString());
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    /// <summary>
    /// Reads the model ids out of a provider answer. The parser is deliberately forgiving: a
    /// provider that returns a shape this build does not know yields an empty list rather than an
    /// exception, because the catalog is a suggestion and never a requirement.
    /// </summary>
    /// <param name="payload">Raw response body.</param>
    /// <returns>Deduplicated models sorted by id; empty when nothing could be read.</returns>
    private static IReadOnlyList<ModelCatalogEntry> ParseModels(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return [];
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(payload);
        }
        catch (JsonException)
        {
            return [];
        }

        using (document)
        {
            var root = document.RootElement;

            // "data" is the OpenAI-compatible shape of LM Studio, Ollama (/v1) and OpenRouter;
            // "models" is Ollama's native /api/tags answer, accepted so a bare host address works.
            if (!TryGetArray(root, "data", out var entries)
                && !TryGetArray(root, "models", out entries)
                && root.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            if (root.ValueKind == JsonValueKind.Array)
            {
                entries = root;
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var models = new List<ModelCatalogEntry>();

            foreach (var entry in entries.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.String)
                {
                    var text = entry.GetString();

                    if (!string.IsNullOrWhiteSpace(text) && seen.Add(text.Trim()))
                    {
                        models.Add(new ModelCatalogEntry(
                            text.Trim(),
                            Capabilities: ModelCapabilities.Unknown));
                    }

                    continue;
                }

                if (entry.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                var id = ReadString(entry, "id") ?? ReadString(entry, "name") ?? ReadString(entry, "model");

                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id.Trim()))
                {
                    continue;
                }

                var name = ReadString(entry, "name");

                models.Add(new ModelCatalogEntry(
                    id.Trim(),
                    string.Equals(name, id, StringComparison.Ordinal) ? null : name,
                    ReadString(entry, "owned_by"),
                    ReadPricing(entry),
                    ReadInt32(entry, "context_length"),
                    ReadCapabilities(entry)));
            }

            models.Sort(static (left, right) => string.CompareOrdinal(left.Id, right.Id));

            return models;
        }
    }

    /// <summary>
    /// Complements each entry with the cached public model database: everything the provider
    /// reported itself wins, and only the gaps are filled from the snapshot. An entry the snapshot
    /// does not know keeps its capabilities <see cref="ModelCapabilities.Unknown"/>.
    /// </summary>
    /// <param name="models">Models as reported by the provider.</param>
    /// <returns>The enriched list, unchanged when no snapshot is available.</returns>
    private IReadOnlyList<ModelCatalogEntry> Enrich(IReadOnlyList<ModelCatalogEntry> models)
    {
        if (_metadata is null || models.Count == 0)
        {
            return models;
        }

        var enriched = new List<ModelCatalogEntry>(models.Count);
        var enrichedCount = 0;

        foreach (var model in models)
        {
            var known = _metadata.Find(model.Id);

            if (known is null)
            {
                enriched.Add(model);

                continue;
            }

            // The snapshot is the authoritative source: a capability the provider itself reported
            // wins, everything else comes from the cached database. Nothing is guessed from the
            // model name any more, so an unknown entry stays unknown instead of claiming a
            // capability the model may not have.
            var capabilities = model.Capabilities is { IsReported: true } reported
                ? reported
                : known.Capabilities ?? ModelCapabilities.Unknown;

            enriched.Add(model with
            {
                DisplayName = model.DisplayName ?? known.Name,
                Pricing = model.Pricing ?? known.Pricing,
                ContextLength = model.ContextLength ?? known.ContextLength,
                OutputLength = model.OutputLength ?? known.OutputLength,
                Capabilities = capabilities,
            });

            enrichedCount++;
        }

        if (enrichedCount > 0)
        {
            _logger?.LogDebug("Model catalog enriched {Count} model(s) from the local snapshot", enrichedCount);
        }

        return enriched;
    }

    private static bool TryGetArray(JsonElement root, string property, out JsonElement array)
    {
        array = default;

        return root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty(property, out array)
            && array.ValueKind == JsonValueKind.Array;
    }

    private static string? ReadString(JsonElement entry, string property)
    {
        if (!entry.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString();

        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    /// <summary>
    /// Reads the OpenRouter <c>pricing</c> object. Both the per-token amounts and a plain number
    /// are accepted, because some providers send numbers instead of the decimal strings
    /// OpenRouter uses.
    /// </summary>
    private static ModelPricing? ReadPricing(JsonElement entry)
    {
        if (!entry.TryGetProperty("pricing", out var pricing) || pricing.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var result = new ModelPricing(
            ReadDecimal(pricing, "prompt"),
            ReadDecimal(pricing, "completion"),
            ReadDecimal(pricing, "request"));

        return result.IsKnown ? result : null;
    }

    private static decimal? ReadDecimal(JsonElement parent, string property)
    {
        if (!parent.TryGetProperty(property, out var value))
        {
            return null;
        }

        switch (value.ValueKind)
        {
            case JsonValueKind.Number:
                return value.TryGetDecimal(out var number) && number >= 0m ? number : null;

            case JsonValueKind.String:
                return decimal.TryParse(
                    value.GetString(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var parsed) && parsed >= 0m
                    ? parsed
                    : null;

            default:
                return null;
        }
    }

    /// <summary>
    /// Reads the capabilities a provider publishes for one entry. Nothing here is standard, so
    /// every shape is optional: OpenRouter sends <c>architecture.input_modalities</c> plus
    /// <c>supported_parameters</c>, LM Studio's native listing a <c>type</c>, and an Ollama-shaped
    /// entry a <c>capabilities</c> array. When none of them is present the entry stays unknown and
    /// the cached snapshot decides (see <see cref="Enrich"/>); the model name is not used as a
    /// guess.
    /// </summary>
    /// <param name="entry">One model object of the listing.</param>
    /// <returns>The capabilities of the entry, never <see langword="null"/>.</returns>
    private static ModelCapabilities ReadCapabilities(JsonElement entry)
    {
        var flags = ModelCapability.None;
        var reported = false;

        if (entry.TryGetProperty("architecture", out var architecture)
            && architecture.ValueKind == JsonValueKind.Object
            && TryGetCapabilityArray(architecture, "input_modalities", out var modalities))
        {
            reported = true;

            foreach (var modality in modalities.EnumerateArray())
            {
                if (modality.ValueKind == JsonValueKind.String
                    && modality.GetString() is { } text
                    && text.Contains("image", StringComparison.OrdinalIgnoreCase))
                {
                    flags |= ModelCapability.Vision;
                }
            }
        }

        if (TryGetCapabilityArray(entry, "supported_parameters", out var parameters))
        {
            reported = true;

            foreach (var parameter in parameters.EnumerateArray())
            {
                if (parameter.ValueKind != JsonValueKind.String
                    || parameter.GetString() is not { } text)
                {
                    continue;
                }

                if (text.Contains("reasoning", StringComparison.OrdinalIgnoreCase))
                {
                    flags |= ModelCapability.Reasoning;
                }
                else if (text.Equals("tools", StringComparison.OrdinalIgnoreCase)
                    || text.Equals("tool_choice", StringComparison.OrdinalIgnoreCase)
                    || text.Equals("function_call", StringComparison.OrdinalIgnoreCase))
                {
                    flags |= ModelCapability.ToolCalling;
                }
            }
        }

        if (TryGetCapabilityArray(entry, "capabilities", out var capabilities))
        {
            reported = true;

            foreach (var capability in capabilities.EnumerateArray())
            {
                if (capability.ValueKind != JsonValueKind.String
                    || capability.GetString() is not { } text)
                {
                    continue;
                }

                flags |= text.ToLowerInvariant() switch
                {
                    "vision" => ModelCapability.Vision,
                    "thinking" or "reasoning" => ModelCapability.Reasoning,
                    "tools" => ModelCapability.ToolCalling,
                    _ => ModelCapability.None,
                };
            }
        }

        // LM Studio's native listing distinguishes plain text models from vision-language ones.
        if (entry.TryGetProperty("type", out var type)
            && type.ValueKind == JsonValueKind.String
            && type.GetString() is { } modelType)
        {
            reported = true;

            if (modelType.Equals("vlm", StringComparison.OrdinalIgnoreCase))
            {
                flags |= ModelCapability.Vision;
            }
        }

        return reported
            ? new ModelCapabilities(flags, IsReported: true)
            : ModelCapabilities.Unknown;
    }

    private static bool TryGetCapabilityArray(JsonElement parent, string property, out JsonElement array)
    {
        array = default;

        return parent.TryGetProperty(property, out array) && array.ValueKind == JsonValueKind.Array;
    }

    private static int? ReadInt32(JsonElement entry, string property)
    {
        if (!entry.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.Number)
        {
            return null;
        }

        return value.TryGetInt32(out var number) && number > 0 ? number : null;
    }
}
