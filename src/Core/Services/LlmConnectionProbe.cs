using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Probes the provider of a profile with a single <c>GET {endpoint}/models</c> request. That route
/// answers without generating tokens and without loading a model, so the check is safe to run at
/// startup and on every settings change.
/// </summary>
public sealed class LlmConnectionProbe : ILlmConnectionProbe, IDisposable
{
    /// <summary>Default deadline for the whole request.</summary>
    public static readonly TimeSpan DefaultProbeTimeout = TimeSpan.FromSeconds(6);

    private readonly IAppSettingsService _settings;
    private readonly IModelProviderCatalog? _providers;
    private readonly ILogger<LlmConnectionProbe>? _logger;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly TimeSpan _probeTimeout;

    /// <summary>Initializes a new instance of the <see cref="LlmConnectionProbe"/> class.</summary>
    /// <param name="settings">Settings used when no provider catalog was supplied.</param>
    /// <param name="httpClient">Client to use; a private instance is created when omitted.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="probeTimeout">Optional deadline override.</param>
    public LlmConnectionProbe(
        IAppSettingsService settings,
        HttpClient? httpClient = null,
        ILogger<LlmConnectionProbe>? logger = null,
        TimeSpan? probeTimeout = null)
        : this(settings, providers: null, httpClient, logger, probeTimeout)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LlmConnectionProbe"/> class.</summary>
    /// <param name="settings">Settings that carry the provider profiles.</param>
    /// <param name="providers">
    /// Catalog that resolves the profile to probe; when omitted, the active profile is taken from
    /// <paramref name="settings"/>.
    /// </param>
    /// <param name="httpClient">Client to use; a private instance is created when omitted.</param>
    /// <param name="logger">Optional logger.</param>
    /// <param name="probeTimeout">Optional deadline override.</param>
    public LlmConnectionProbe(
        IAppSettingsService settings,
        IModelProviderCatalog? providers,
        HttpClient? httpClient = null,
        ILogger<LlmConnectionProbe>? logger = null,
        TimeSpan? probeTimeout = null)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;
        _providers = providers;
        _logger = logger;
        _probeTimeout = probeTimeout ?? DefaultProbeTimeout;

        if (httpClient is null)
        {
            // The deadline is enforced by the linked token below, so the client itself must not
            // impose a second, longer timeout on top of it.
            _httpClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
            _ownsHttpClient = true;
        }
        else
        {
            _httpClient = httpClient;
        }
    }

    /// <inheritdoc />
    public Task<LlmConnectionResult> ProbeAsync(CancellationToken cancellationToken = default)
        => ProbeAsync(_providers?.ActiveProfile, cancellationToken);

    /// <inheritdoc />
    public async Task<LlmConnectionResult> ProbeAsync(
        ModelProviderProfile? profile,
        CancellationToken cancellationToken = default)
    {
        profile ??= _providers?.ActiveProfile ?? _settings.Current.ResolveActiveProvider();

        if (!profile.TryGetEndpointUri(out var baseUri))
        {
            var invalidReason = string.IsNullOrWhiteSpace(profile.Endpoint)
                ? "no endpoint configured"
                : $"endpoint '{profile.Endpoint}' is not an absolute http(s) address";

            _logger?.LogWarning("LLM endpoint is not usable: {Reason}", invalidReason);

            return LlmConnectionResult.Failed(
                LlmConnectionFailureKind.NotReachable,
                detail: invalidReason,
                endpoint: profile.Endpoint);
        }

        // The probe target is the OpenAI-compatible model listing route; building it is shared
        // with the model catalog so both always address the same resource.
        var uri = ModelProviderDefaults.BuildModelsUri(baseUri);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_probeTimeout);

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

        try
        {
            // Only the headers are needed; the body of /models is irrelevant for reachability.
            using var response = await _httpClient
                .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                .ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                return new LlmConnectionResult(true, LlmConnectionFailureKind.None, Endpoint: uri.ToString());
            }

            var status = (int)response.StatusCode;
            var detail = $"HTTP {status} {response.ReasonPhrase}".TrimEnd();

            _logger?.LogWarning("LLM endpoint {Endpoint} answered {Status}.", uri, status);

            return status switch
            {
                401 or 403 => LlmConnectionResult.Failed(
                    LlmConnectionFailureKind.Unauthorized, status, detail, uri.ToString()),
                404 => LlmConnectionResult.Failed(
                    LlmConnectionFailureKind.NotFound, status, detail, uri.ToString()),
                _ => LlmConnectionResult.Failed(
                    LlmConnectionFailureKind.Unexpected, status, detail, uri.ToString()),
            };
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger?.LogWarning("LLM endpoint {Endpoint} did not answer within {Timeout}.", uri, _probeTimeout);

            return LlmConnectionResult.Failed(
                LlmConnectionFailureKind.Timeout,
                detail: $"{_probeTimeout.TotalSeconds:0.#}s",
                endpoint: uri.ToString());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Connection refused, DNS failure, TLS error — from the user's point of view all of
            // these mean "the service is not there".
            _logger?.LogWarning(ex, "LLM endpoint {Endpoint} could not be reached.", uri);

            return LlmConnectionResult.Failed(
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
}
