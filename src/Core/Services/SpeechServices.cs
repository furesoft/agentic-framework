using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Default speech recognition: reports "not configured" instead of failing at runtime.
/// </summary>
/// <remarks>
/// Registered with <c>TryAddSingleton</c>, so a host that knows the transcription endpoint replaces
/// it. Keeping the no-op in the core means the channel never has to null-check the dependency.
/// </remarks>
public sealed class NullSpeechRecognitionService : ISpeechRecognitionService
{
    /// <inheritdoc />
    public bool IsConfigured => false;

    /// <inheritdoc />
    public Task<SpeechTranscript> TranscribeAsync(
        Stream audio,
        string fileName,
        string? language = null,
        CancellationToken cancellationToken = default)
        => Task.FromResult(SpeechTranscript.Failed("No speech recognition service is registered."));
}

/// <summary>
/// Default speech rendering: never produces audio.
/// </summary>
public sealed class NullSpeechAudioFileService : ISpeechAudioFileService
{
    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public Task<SpeechAudio?> SynthesizeAsync(string text, CancellationToken cancellationToken = default)
        => Task.FromResult<SpeechAudio?>(null);
}

/// <summary>
/// Default speech synthesis: has no voice and speaks nothing.
/// </summary>
/// <remarks>
/// Registered with <c>TryAddSingleton</c>, so the desktop host replaces it with the engine of the
/// operating system. Keeping the no-op in the core means the chat page never has to null-check the
/// dependency; it asks <see cref="IsAvailable"/> and hides its speak buttons when it answers
/// <see langword="false"/>.
/// </remarks>
public sealed class NullSpeechSynthesisService : ISpeechSynthesisService
{
    /// <summary>Gets the shared instance, which has no state.</summary>
    public static NullSpeechSynthesisService Instance { get; } = new();

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public Task<IReadOnlyList<SpeechVoice>> GetVoicesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<SpeechVoice>>([]);

    /// <inheritdoc />
    public Task SpeakAsync(
        string text,
        SpeechSynthesisOptions? options = null,
        CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    /// <inheritdoc />
    public Task StopAsync() => Task.CompletedTask;
}

/// <summary>
/// Speech recognition against an OpenAI-compatible <c>/audio/transcriptions</c> route.
/// </summary>
/// <remarks>
/// The same shape LM Studio, OpenAI and Groq expose, so the settings page can accept any base URL
/// that ends in <c>/v1</c>. The request is a multipart upload with the model name; the answer is
/// plain text or JSON depending on the server, which is why both shapes are accepted.
/// </remarks>
public sealed class OpenAiSpeechRecognitionService : ISpeechRecognitionService
{
    private readonly Func<(string? Endpoint, string? Model, string? ApiKey)> _configuration;
    private readonly HttpClient _http;
    private readonly ILogger<OpenAiSpeechRecognitionService>? _logger;

    /// <summary>Initializes a new instance of the <see cref="OpenAiSpeechRecognitionService"/> class.</summary>
    /// <param name="configuration">Returns the current endpoint, model and key.</param>
    /// <param name="httpClient">Client to use; a default one is created when omitted.</param>
    /// <param name="logger">Optional logger.</param>
    public OpenAiSpeechRecognitionService(
        Func<(string? Endpoint, string? Model, string? ApiKey)> configuration,
        HttpClient? httpClient = null,
        ILogger<OpenAiSpeechRecognitionService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        _configuration = configuration;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsConfigured
    {
        get
        {
            var (endpoint, model, _) = _configuration();

            return !string.IsNullOrWhiteSpace(endpoint) && !string.IsNullOrWhiteSpace(model);
        }
    }

    /// <inheritdoc />
    public async Task<SpeechTranscript> TranscribeAsync(
        Stream audio,
        string fileName,
        string? language = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(audio);

        var (endpoint, model, apiKey) = _configuration();

        if (string.IsNullOrWhiteSpace(endpoint) || string.IsNullOrWhiteSpace(model))
        {
            return SpeechTranscript.Failed("No transcription endpoint is configured.");
        }

        try
        {
            using var form = new MultipartFormDataContent
            {
                { new StringContent(model), "model" },
                { new StreamContent(audio), "file", string.IsNullOrWhiteSpace(fileName) ? "audio.ogg" : fileName },
            };

            if (!string.IsNullOrWhiteSpace(language))
            {
                form.Add(new StringContent(language), "language");
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                endpoint.TrimEnd('/') + "/audio/transcriptions")
            {
                Content = form,
            };

            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer",
                    apiKey);
            }

            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                _logger?.LogWarning("Transcription failed with {Status}: {Body}", response.StatusCode, body);
                return SpeechTranscript.Failed($"HTTP {(int)response.StatusCode}");
            }

            return new SpeechTranscript(true, ExtractText(body));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            _logger?.LogWarning(ex, "Transcription request failed.");
            return SpeechTranscript.Failed(ex.Message);
        }
    }

    /// <summary>
    /// Accepts a JSON answer (<c>{"text": "…"}</c>) as well as a plain text body, because the
    /// compatible servers disagree on the shape.
    /// </summary>
    private static string ExtractText(string body)
    {
        var trimmed = body.Trim();

        if (!trimmed.StartsWith('{'))
        {
            return trimmed;
        }

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(trimmed);

            return document.RootElement.TryGetProperty("text", out var text) ? text.GetString() ?? string.Empty : string.Empty;
        }
        catch (System.Text.Json.JsonException)
        {
            return trimmed;
        }
    }
}
