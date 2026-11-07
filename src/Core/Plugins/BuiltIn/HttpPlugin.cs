using System;
using System.ComponentModel;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Minimal HTTP access for Semantic Kernel (GET only, http/https only).
/// Responses are truncated to <see cref="MaxCharacters"/> characters so the
/// model context does not grow uncontrolled.
/// </summary>
public sealed class HttpPlugin : IDisposable
{
    /// <summary>Upper limit for returned characters.</summary>
    public const int MaxCharacters = 200_000;

    private readonly HttpClient _httpClient;
    private readonly bool _ownsClient;

    public HttpPlugin(HttpClient? httpClient = null)
    {
        if (httpClient is null)
        {
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "AvaloniaAgentWorkspace/1.0");
            _ownsClient = true;
        }
        else
        {
            _httpClient = httpClient;
            _ownsClient = false;
        }
    }

    /// <summary>Performs a GET request and returns the response text.</summary>
    [KernelFunction("http_get")]
    [Description("Performs an HTTP GET request against an absolute http or https URL and returns the response body as text, truncated to 200000 characters.")]
    public async Task<string> HttpGetAsync(
        [Description("Absolute http or https URL.")] string url,
        CancellationToken cancellationToken = default)
    {
        var uri = ParseUri(url);

        using var response = await _httpClient
            .GetAsync(uri, cancellationToken)
            .ConfigureAwait(false);

        response.EnsureSuccessStatusCode();

        var content = await response.Content
            .ReadAsStringAsync(cancellationToken)
            .ConfigureAwait(false);

        return content.Length <= MaxCharacters ? content : content[..MaxCharacters];
    }

    public void Dispose()
    {
        if (_ownsClient)
        {
            _httpClient.Dispose();
        }
    }

    private static Uri ParseUri(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            throw new ArgumentException($"'{url}' is not an absolute URL.", nameof(url));
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new ArgumentException(
                $"Only http and https URLs are supported, but the scheme was '{uri.Scheme}'.",
                nameof(url));
        }

        return uri;
    }
}
