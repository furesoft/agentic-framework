using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Keeps a local copy of the public <c>models.dev</c> database and answers capability, token-limit
/// and price questions from it.
/// </summary>
/// <remarks>
/// <para>
/// The copy lives next to the settings file and is refreshed at most once per
/// <see cref="DefaultMaxAge"/>: a start within that window reads the file and issues no request.
/// A failed download never clears the copy that is already there, so the application keeps working
/// offline; when no copy exists at all every lookup simply answers <see langword="null"/> and the
/// model list falls back to what the provider itself reported (or to
/// <see cref="ModelCapabilities.Unknown"/>).
/// </para>
/// <para>
/// The snapshot is provider-agnostic. An entry published by several providers is merged once, so a
/// model that a local server reports under its own id still finds the description of the same
/// model at the vendor.
/// </para>
/// </remarks>
public sealed class ModelsDevCatalogService : IModelMetadataSource, IDisposable
{
    /// <summary>Address of the snapshot that carries capabilities, limits and prices.</summary>
    public const string DefaultCatalogUri = "https://models.dev/api.json";

    /// <summary>Name of the file the snapshot is cached in.</summary>
    public const string CacheFileName = "models-dev.json";

    /// <summary>
    /// Age at which the cached snapshot is replaced. One day keeps the data accurate enough for a
    /// hint in a model list while making the download a once-a-day event.
    /// </summary>
    public static readonly TimeSpan DefaultMaxAge = TimeSpan.FromDays(1);

    /// <summary>Deadline of the download, so a hanging server cannot block a start.</summary>
    public static readonly TimeSpan DefaultDownloadTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Prices of the source are amounts per million tokens, while
    /// <see cref="ModelPricing"/> stores amounts per token.
    /// </summary>
    private const decimal PriceUnitsPerToken = 1_000_000m;

    private readonly IAppSettingsService _settings;
    private readonly ILogger<ModelsDevCatalogService>? _logger;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _maxAge;
    private readonly TimeSpan _downloadTimeout;
    private readonly string? _cacheFilePath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private Dictionary<string, ModelMetadata>? _index;
    private bool _isFresh;

    /// <summary>Initializes a new instance of the <see cref="ModelsDevCatalogService"/> class.</summary>
    /// <param name="settings">Settings that decide where the cache copy is kept.</param>
    /// <param name="httpClient">Client to use; a private instance is created when omitted.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="timeProvider">Clock used to judge the age of the cache copy.</param>
    /// <param name="maxAge">Optional override of the refresh interval.</param>
    /// <param name="cacheFilePath">Optional explicit cache path, mainly for tests.</param>
    /// <param name="downloadTimeout">Optional override of the download deadline.</param>
    public ModelsDevCatalogService(
        IAppSettingsService settings,
        HttpClient? httpClient = null,
        ILogger<ModelsDevCatalogService>? logger = null,
        TimeProvider? timeProvider = null,
        TimeSpan? maxAge = null,
        string? cacheFilePath = null,
        TimeSpan? downloadTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _logger = logger;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _maxAge = maxAge ?? DefaultMaxAge;
        _cacheFilePath = cacheFilePath;
        _downloadTimeout = downloadTimeout ?? DefaultDownloadTimeout;

        if (httpClient is null)
        {
            _httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            _ownsHttpClient = true;
        }
        else
        {
            _httpClient = httpClient;
        }
    }

    /// <inheritdoc />
    public async Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var path = ResolveCachePath();

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (_index is null)
            {
                await LoadFromDiskAsync(path).ConfigureAwait(false);
            }

            if (_isFresh)
            {
                return _index is not null;
            }

            if (await TryDownloadAsync(path, cancellationToken).ConfigureAwait(false))
            {
                _isFresh = true;

                return true;
            }

            return _index is not null;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public ModelMetadata? Find(string? modelId)
    {
        var index = _index;

        if (index is null || index.Count == 0 || string.IsNullOrWhiteSpace(modelId))
        {
            return null;
        }

        var trimmed = modelId.Trim();

        foreach (var key in BuildKeys(trimmed))
        {
            if (index.TryGetValue(key, out var exact))
            {
                return exact;
            }
        }

        return FindByTokens(index, trimmed);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _gate.Dispose();

        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    /// <summary>Resolves the file the snapshot is kept in.</summary>
    private string ResolveCachePath()
        => _cacheFilePath
            ?? Path.Combine(AppSettingsPaths.ResolveDataDirectory(_settings.Current), CacheFileName);

    private async Task LoadFromDiskAsync(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            var payload = await File.ReadAllTextAsync(path).ConfigureAwait(false);
            var loaded = Parse(payload);

            if (loaded.Count > 0)
            {
                _index = loaded;
                _isFresh = _timeProvider.GetUtcNow() - File.GetLastWriteTimeUtc(path) < _maxAge;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _logger?.LogDebug(ex, "Cached model snapshot could not be read from {Path}", path);
        }
    }

    private async Task<bool> TryDownloadAsync(string path, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_downloadTimeout);

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, DefaultCatalogUri);
            using var response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseContentRead, timeout.Token)
                .ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                _logger?.LogDebug(
                    "Model snapshot download failed: HTTP {Status}",
                    (int)response.StatusCode);

                return false;
            }

            var payload = await response.Content
                .ReadAsStringAsync(timeout.Token)
                .ConfigureAwait(false);

            var parsed = Parse(payload);

            if (parsed.Count == 0)
            {
                _logger?.LogDebug("Model snapshot download carried no usable entry");
                return false;
            }

            _index = parsed;

            // The copy on disk is what makes the next start cheap; a failure to write it must not
            // discard the data that has just been parsed.
            await TryWriteAsync(path, payload).ConfigureAwait(false);

            _logger?.LogDebug("Model snapshot refreshed with {Count} model(s)", parsed.Count);

            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger?.LogDebug("Model snapshot download timed out after {Timeout}", _downloadTimeout);

            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger?.LogDebug(ex, "Model snapshot download failed");

            return false;
        }
    }

    private async Task TryWriteAsync(string path, string payload)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.WriteAllTextAsync(path, payload).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger?.LogDebug(ex, "Model snapshot could not be cached at {Path}", path);
        }
    }

    /// <summary>
    /// Turns a snapshot into a lookup table. Both shapes the source offers are accepted: the
    /// per-provider <c>api.json</c> (<c>{provider: {models: {...}}}</c>) and the flat
    /// <c>models.json</c> (<c>{id: model}</c>). Anything else yields an empty table instead of an
    /// exception.
    /// </summary>
    /// <param name="payload">Raw snapshot text.</param>
    /// <returns>Lookup by normalized model id; empty when nothing could be read.</returns>
    internal static Dictionary<string, ModelMetadata> Parse(string payload)
    {
        var index = new Dictionary<string, ModelMetadata>(StringComparer.Ordinal);

        if (string.IsNullOrWhiteSpace(payload))
        {
            return index;
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(payload);
        }
        catch (JsonException)
        {
            return index;
        }

        using (document)
        {
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return index;
            }

            foreach (var provider in root.EnumerateObject())
            {
                if (provider.Value.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (provider.Value.TryGetProperty("models", out var models)
                    && models.ValueKind == JsonValueKind.Object)
                {
                    foreach (var model in models.EnumerateObject())
                    {
                        Add(index, model.Value, fallbackId: model.Name, providerName: provider.Name);
                    }

                    continue;
                }

                Add(index, provider.Value, fallbackId: provider.Name, providerName: null);
            }
        }

        return index;
    }

    private static void Add(
        Dictionary<string, ModelMetadata> index,
        JsonElement element,
        string fallbackId,
        string? providerName)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        var id = ReadString(element, "id") ?? fallbackId;

        if (string.IsNullOrWhiteSpace(id))
        {
            return;
        }

        var metadata = new ModelMetadata(
            id,
            ReadString(element, "name"),
            ReadCapabilities(element),
            ReadLimit(element, "context"),
            ReadLimit(element, "output"),
            ReadPricing(element));

        var qualified = string.IsNullOrEmpty(providerName)
            ? null
            : $"{providerName}/{id}";

        foreach (var candidate in new[] { id, qualified })
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            foreach (var key in BuildKeys(candidate))
            {
                index[key] = index.TryGetValue(key, out var existing)
                    ? existing.Merge(metadata)
                    : metadata;
            }
        }
    }

    /// <summary>
    /// Builds the lookup keys of one id: the whole id and its last path segment, because a local
    /// server reports <c>llama-3.2-3b-instruct</c> while the snapshot may store
    /// <c>meta-llama/llama-3.2-3b-instruct</c>.
    /// </summary>
    private static IEnumerable<string> BuildKeys(string id)
    {
        var lowered = id.Trim().ToLowerInvariant();
        var segment = lowered[(lowered.LastIndexOfAny(['/', '\\']) + 1)..];

        var whole = Normalize(lowered);

        if (whole.Length > 0)
        {
            yield return whole;
        }

        var tail = Normalize(segment);

        if (tail.Length > 0 && tail != whole)
        {
            yield return tail;
        }
    }

    /// <summary>
    /// Reduces an id to lowercase letters and digits, so <c>llama-3.2:11b</c> and
    /// <c>Llama_3.2-11B</c> share one key.
    /// </summary>
    private static string Normalize(string value)
    {
        Span<char> buffer = value.Length <= 128 ? stackalloc char[value.Length] : new char[value.Length];
        var length = 0;

        foreach (var character in value)
        {
            if (char.IsAsciiLetterOrDigit(character))
            {
                buffer[length++] = char.ToLowerInvariant(character);
            }
        }

        return new string(buffer[..length]);
    }

    /// <summary>
    /// Last resort for ids that differ in punctuation, order or vendor prefix: every word of the
    /// query must appear in a candidate, and the shortest such candidate wins, so
    /// <c>llama3.2-vision:11b</c> finds <c>llama-3.2-11b-vision-instruct</c> without letting a
    /// single common word match everything.
    /// </summary>
    private static ModelMetadata? FindByTokens(Dictionary<string, ModelMetadata> index, string modelId)
    {
        var query = Tokenize(modelId);

        if (query.Count < 2)
        {
            return null;
        }

        ModelMetadata? best = null;
        var bestLength = int.MaxValue;

        foreach (var (key, metadata) in index)
        {
            if (key.Length < 4 || key.Length > bestLength || !ContainsAll(key, query))
            {
                continue;
            }

            best = metadata;
            bestLength = key.Length;
        }

        return best;
    }

    private static List<string> Tokenize(string value)
    {
        var tokens = new List<string>();
        var start = -1;

        for (var i = 0; i <= value.Length; i++)
        {
            var isWord = i < value.Length && char.IsAsciiLetterOrDigit(value[i]);

            if (isWord && start < 0)
            {
                start = i;
            }
            else if (!isWord && start >= 0)
            {
                tokens.Add(value[start..i].ToLowerInvariant());
                start = -1;
            }
        }

        return tokens;
    }

    private static bool ContainsAll(string key, List<string> tokens)
    {
        foreach (var token in tokens)
        {
            if (!key.Contains(token, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static ModelCapabilities? ReadCapabilities(JsonElement element)
    {
        var flags = ModelCapability.None;
        var reported = false;

        if (element.TryGetProperty("modalities", out var modalities)
            && modalities.ValueKind == JsonValueKind.Object
            && modalities.TryGetProperty("input", out var inputs)
            && inputs.ValueKind == JsonValueKind.Array)
        {
            reported = true;

            foreach (var input in inputs.EnumerateArray())
            {
                if (input.ValueKind == JsonValueKind.String
                    && input.GetString() is { } modality
                    && (modality.Equals("image", StringComparison.OrdinalIgnoreCase)
                        || modality.Equals("pdf", StringComparison.OrdinalIgnoreCase)))
                {
                    flags |= ModelCapability.Vision;
                }
            }
        }

        if (TryReadBoolean(element, "attachment") is { } attachment)
        {
            reported = true;

            if (attachment)
            {
                flags |= ModelCapability.Vision;
            }
        }

        if (TryReadBoolean(element, "reasoning") is { } reasoning)
        {
            reported = true;

            if (reasoning)
            {
                flags |= ModelCapability.Reasoning;
            }
        }

        if (TryReadBoolean(element, "tool_call") is { } toolCall)
        {
            reported = true;

            if (toolCall)
            {
                flags |= ModelCapability.ToolCalling;
            }
        }

        return reported ? new ModelCapabilities(flags, IsReported: true) : null;
    }

    private static bool? TryReadBoolean(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null,
        };
    }

    private static int? ReadLimit(JsonElement element, string property)
    {
        if (!element.TryGetProperty("limit", out var limit)
            || limit.ValueKind != JsonValueKind.Object
            || !limit.TryGetProperty(property, out var value)
            || value.ValueKind != JsonValueKind.Number)
        {
            return null;
        }

        return value.TryGetInt32(out var number) && number > 0 ? number : null;
    }

    /// <summary>
    /// Reads the <c>cost</c> object and converts it from "amount per million tokens" to the
    /// per-token value <see cref="ModelPricing"/> stores. The provider-specific cache prices have
    /// no place in that record and are dropped.
    /// </summary>
    private static ModelPricing? ReadPricing(JsonElement element)
    {
        if (!element.TryGetProperty("cost", out var cost) || cost.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        var pricing = new ModelPricing(
            PerToken(ReadDecimal(cost, "input")),
            PerToken(ReadDecimal(cost, "output")));

        return pricing.IsKnown ? pricing : null;
    }

    private static decimal? PerToken(decimal? perMillion)
        => perMillion is null ? null : perMillion.Value / PriceUnitsPerToken;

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

    private static string? ReadString(JsonElement element, string property)
    {
        if (!element.TryGetProperty(property, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString();

        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
