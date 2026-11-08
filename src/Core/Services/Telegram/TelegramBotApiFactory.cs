using System.Net.Http;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services.Telegram;

/// <summary>
/// Creates <see cref="TelegramBotApi"/> instances that share one connection pool.
/// </summary>
/// <remarks>
/// A socket per client would be wasteful for a channel that rebuilds its client on every token
/// change, so the factory keeps one <see cref="HttpClient"/> for all of them and never disposes it.
/// </remarks>
public sealed class TelegramBotApiFactory : ITelegramBotApiFactory
{
    private readonly HttpClient _http;

    /// <summary>Initializes a new instance of the <see cref="TelegramBotApiFactory"/> class.</summary>
    /// <param name="httpClient">Optional client; a default one is created when omitted.</param>
    public TelegramBotApiFactory(HttpClient? httpClient = null)
        => _http = httpClient ?? new HttpClient { Timeout = TimeSpan.FromMinutes(2) };

    /// <inheritdoc />
    public ITelegramBotApi Create(string token) => new TelegramBotApi(token, _http);
}
