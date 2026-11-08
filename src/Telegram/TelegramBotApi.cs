using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace AvaloniaAgentWorkspace.Telegram;

/// <summary>
/// Minimal client for the Telegram Bot API over HTTPS.
/// </summary>
/// <remarks>
/// One instance belongs to one token: the token is part of the URL path, so changing it in the
/// settings creates a new client. File downloads go through the separate <c>/file/bot…</c> route,
/// which is why the token is kept as a field and not only baked into the base address.
/// </remarks>
public sealed class TelegramBotApi : ITelegramBotApi, IDisposable
{
    private const string ApiRoot = "https://api.telegram.org/";
    private const string FileRoot = "https://api.telegram.org/file/";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly string _token;
    private readonly bool _ownsClient;

    /// <summary>Initializes a new instance of the <see cref="TelegramBotApi"/> class.</summary>
    /// <param name="token">Bot token as issued by BotFather.</param>
    /// <param name="httpClient">Client to use; a default one is created when omitted.</param>
    public TelegramBotApi(string token, HttpClient? httpClient = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        _token = token.Trim();
        _ownsClient = httpClient is null;
        _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(2) };

        TokenFingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(_token)))[..12];
    }

    /// <inheritdoc />
    public string TokenFingerprint { get; }

    private string MethodUrl(string method) => $"{ApiRoot}bot{_token}/{method}";

    /// <inheritdoc />
    public async Task<TelegramPollResult> GetUpdatesAsync(
        long offset,
        int timeoutSeconds,
        CancellationToken cancellationToken = default)
    {
        var payload = new Dictionary<string, object?>
        {
            ["offset"] = offset,
            ["timeout"] = Math.Max(0, timeoutSeconds),
            ["allowed_updates"] = new[] { "message", "callback_query" },
        };

        try
        {
            using var response = await PostJsonAsync("getUpdates", payload, cancellationToken).ConfigureAwait(false);
            using var document = await ReadDocumentAsync(response, cancellationToken).ConfigureAwait(false);

            var result = ReadResult(document.RootElement);

            return result.Ok
                ? new TelegramPollResult(TelegramUpdateParser.ParseUpdates(document.RootElement), result)
                : TelegramPollResult.Failed(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            // A network hiccup must not end the poller; the loop backs off and tries again.
            return TelegramPollResult.Failed(TelegramBotResult.Failure(null, ex.Message));
        }
    }

    /// <inheritdoc />
    public Task<TelegramBotResult> DeleteWebhookAsync(CancellationToken cancellationToken = default)
        => PostAsync("deleteWebhook", new Dictionary<string, object?> { ["drop_pending_updates"] = false }, cancellationToken);

    /// <inheritdoc />
    public async Task<TelegramBotIdentity?> GetMeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await PostJsonAsync("getMe", null, cancellationToken).ConfigureAwait(false);
            using var document = await ReadDocumentAsync(response, cancellationToken).ConfigureAwait(false);

            if (!ReadResult(document.RootElement).Ok ||
                !document.RootElement.TryGetProperty("result", out var result))
            {
                return null;
            }

            var id = result.TryGetProperty("id", out var idElement) ? idElement.GetInt64() : 0;
            var userName = result.TryGetProperty("username", out var nameElement) ? nameElement.GetString() : null;
            var firstName = result.TryGetProperty("first_name", out var firstElement) ? firstElement.GetString() : null;

            return new TelegramBotIdentity(id, userName ?? string.Empty, firstName ?? string.Empty);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<TelegramBotResult> SendMessageAsync(
        long chatId,
        string html,
        CancellationToken cancellationToken = default,
        Action<long>? onSent = null,
        IReadOnlyList<TelegramInlineButton>? buttons = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["chat_id"] = chatId,
            ["text"] = html,
            ["parse_mode"] = "HTML",
            ["link_preview_options"] = new Dictionary<string, object?> { ["is_disabled"] = true },
        };

        if (buttons is { Count: > 0 })
        {
            payload["reply_markup"] = BuildKeyboard(buttons);
        }

        try
        {
            using var response = await PostJsonAsync("sendMessage", payload, cancellationToken).ConfigureAwait(false);
            using var document = await ReadDocumentAsync(response, cancellationToken).ConfigureAwait(false);

            var result = ReadResult(document.RootElement);

            if (result.Ok && onSent is not null &&
                document.RootElement.TryGetProperty("result", out var sent) &&
                sent.TryGetProperty("message_id", out var messageId))
            {
                onSent(messageId.GetInt64());
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return TelegramBotResult.Failure(null, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<TelegramBotResult> EditMessageTextAsync(
        long chatId,
        long messageId,
        string html,
        CancellationToken cancellationToken = default,
        IReadOnlyList<TelegramInlineButton>? buttons = null)
    {
        var payload = new Dictionary<string, object?>
        {
            ["chat_id"] = chatId,
            ["message_id"] = messageId,
            ["text"] = html,
            ["parse_mode"] = "HTML",
            ["link_preview_options"] = new Dictionary<string, object?> { ["is_disabled"] = true },
        };

        // An empty list means "remove the keyboard": the Bot API needs an explicit markup object for
        // that, omitting the field would keep the old buttons.
        if (buttons is not null)
        {
            payload["reply_markup"] = BuildKeyboard(buttons);
        }

        return await PostAsync("editMessageText", payload, cancellationToken).ConfigureAwait(false);
    }

    // The Bot API expects a list of rows. One button per row keeps long labels - model ids, for
    // example - readable on a phone; the previous single row squeezed several buttons together.
    private static Dictionary<string, object?> BuildKeyboard(IReadOnlyList<TelegramInlineButton> buttons)
        => new()
        {
            ["inline_keyboard"] = buttons
                .Select(static button => new[]
                {
                    new Dictionary<string, object?>
                    {
                        ["text"] = button.Text,
                        ["callback_data"] = button.CallbackData,
                    },
                })
                .ToArray(),
        };

    /// <inheritdoc />
    public Task<TelegramBotResult> SendChatActionAsync(
        long chatId,
        string action,
        CancellationToken cancellationToken = default)
        => PostAsync(
            "sendChatAction",
            new Dictionary<string, object?> { ["chat_id"] = chatId, ["action"] = action },
            cancellationToken);

    /// <inheritdoc />
    public Task<TelegramBotResult> SendPhotoAsync(
        long chatId,
        Stream photo,
        string fileName,
        string? caption,
        CancellationToken cancellationToken = default)
        => SendFileAsync("sendPhoto", "photo", chatId, photo, fileName, caption, cancellationToken);

    /// <inheritdoc />
    public Task<TelegramBotResult> SendVoiceAsync(
        long chatId,
        Stream voice,
        string fileName,
        string? caption,
        CancellationToken cancellationToken = default)
        => SendFileAsync("sendVoice", "voice", chatId, voice, fileName, caption, cancellationToken);

    /// <inheritdoc />
    public Task<TelegramBotResult> SendAudioAsync(
        long chatId,
        Stream audio,
        string fileName,
        string? caption,
        CancellationToken cancellationToken = default)
        => SendFileAsync("sendAudio", "audio", chatId, audio, fileName, caption, cancellationToken);

    /// <inheritdoc />
    public Task<TelegramBotResult> AnswerCallbackQueryAsync(
        string callbackQueryId,
        string? text,
        CancellationToken cancellationToken = default)
    {
        var payload = new Dictionary<string, object?> { ["callback_query_id"] = callbackQueryId };

        if (!string.IsNullOrWhiteSpace(text))
        {
            payload["text"] = text;
        }

        return PostAsync("answerCallbackQuery", payload, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<byte[]?> DownloadFileAsync(string fileId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await PostJsonAsync(
                    "getFile",
                    new Dictionary<string, object?> { ["file_id"] = fileId },
                    cancellationToken)
                .ConfigureAwait(false);

            using var document = await ReadDocumentAsync(response, cancellationToken).ConfigureAwait(false);

            if (!ReadResult(document.RootElement).Ok ||
                !document.RootElement.TryGetProperty("result", out var result) ||
                !result.TryGetProperty("file_path", out var pathElement) ||
                pathElement.GetString() is not { Length: > 0 } path)
            {
                return null;
            }

            using var fileResponse = await _http
                .GetAsync($"{FileRoot}bot{_token}/{path}", HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);

            return fileResponse.IsSuccessStatusCode
                ? await fileResponse.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false)
                : null;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return null;
        }
    }

    /// <summary>Releases the HTTP client when this instance created it.</summary>
    public void Dispose()
    {
        if (_ownsClient)
        {
            _http.Dispose();
        }
    }

    private async Task<TelegramBotResult> PostAsync(
        string method,
        Dictionary<string, object?>? payload,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await PostJsonAsync(method, payload, cancellationToken).ConfigureAwait(false);
            using var document = await ReadDocumentAsync(response, cancellationToken).ConfigureAwait(false);

            return ReadResult(document.RootElement);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return TelegramBotResult.Failure(null, ex.Message);
        }
    }

    private async Task<TelegramBotResult> SendFileAsync(
        string method,
        string fieldName,
        long chatId,
        Stream content,
        string fileName,
        string? caption,
        CancellationToken cancellationToken)
    {
        try
        {
            using var form = new MultipartFormDataContent
            {
                { new StringContent(chatId.ToString(System.Globalization.CultureInfo.InvariantCulture)), "chat_id" },
            };

            if (!string.IsNullOrWhiteSpace(caption))
            {
                form.Add(new StringContent(caption), "caption");
                form.Add(new StringContent("HTML"), "parse_mode");
            }

            form.Add(new StreamContent(content), fieldName, fileName);

            using var response = await _http
                .PostAsync(MethodUrl(method), form, cancellationToken)
                .ConfigureAwait(false);

            using var document = await ReadDocumentAsync(response, cancellationToken).ConfigureAwait(false);

            return ReadResult(document.RootElement);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or IOException)
        {
            return TelegramBotResult.Failure(null, ex.Message);
        }
    }

    private async Task<HttpResponseMessage> PostJsonAsync(
        string method,
        Dictionary<string, object?>? payload,
        CancellationToken cancellationToken)
    {
        var body = new StringContent(
            payload is null ? "{}" : JsonSerializer.Serialize(payload, SerializerOptions),
            Encoding.UTF8,
            "application/json");

        return await _http.PostAsync(MethodUrl(method), body, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<JsonDocument> ReadDocumentAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        // The body is read even for a non-success status: Telegram puts the reason in the JSON, and
        // a 4xx with a description is more useful than the status code alone.
        var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        return string.IsNullOrWhiteSpace(text)
            ? JsonDocument.Parse("{}")
            : JsonDocument.Parse(text);
    }

    private static TelegramBotResult ReadResult(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return TelegramBotResult.Failure(null, "Empty response.");
        }

        var ok = root.TryGetProperty("ok", out var okElement) && okElement.ValueKind == JsonValueKind.True;

        if (ok)
        {
            return TelegramBotResult.Success;
        }

        var errorCode = root.TryGetProperty("error_code", out var codeElement) &&
                        codeElement.ValueKind == JsonValueKind.Number
            ? codeElement.GetInt32()
            : (int?)null;

        var description = root.TryGetProperty("description", out var descriptionElement) &&
                          descriptionElement.ValueKind == JsonValueKind.String
            ? descriptionElement.GetString()
            : null;

        int? retryAfter = null;

        if (root.TryGetProperty("parameters", out var parameters) &&
            parameters.ValueKind == JsonValueKind.Object &&
            parameters.TryGetProperty("retry_after", out var retryElement) &&
            retryElement.ValueKind == JsonValueKind.Number)
        {
            retryAfter = retryElement.GetInt32();
        }

        return TelegramBotResult.Failure(errorCode, description, retryAfter);
    }
}
