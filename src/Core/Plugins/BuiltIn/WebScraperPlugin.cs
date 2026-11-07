using System;
using System.ComponentModel;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Downloads web pages and returns the content that matters for a model:
/// title, meta description, readable text and links. Only absolute http and
/// https URLs are accepted, and the result is truncated to
/// <see cref="MaxTextCharacters"/> characters so the model context stays bounded.
/// </summary>
public sealed class WebScraperPlugin : IDisposable
{
    /// <summary>Upper limit for returned text characters.</summary>
    public const int MaxTextCharacters = 100_000;

    /// <summary>Upper limit for returned links.</summary>
    public const int MaxLinks = 200;

    private readonly HttpClient _httpClient;
    private readonly bool _ownsClient;

    /// <param name="httpClient">
    /// Client to use. When <c>null</c>, the plugin creates and owns its own client.
    /// </param>
    public WebScraperPlugin(HttpClient? httpClient = null)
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

    /// <summary>
    /// Downloads a page and returns title, description, readable text and absolute links.
    /// </summary>
    /// <param name="url">Absolute http or https URL of the page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [KernelFunction("scrape_page")]
    [Description("Downloads an http or https page and returns its final URL, title, meta description, readable text (at most 100000 characters) and absolute links (at most 200).")]
    public async Task<WebPageContent> ScrapePageAsync(
        [Description("Absolute http or https URL of the page to scrape.")] string url,
        CancellationToken cancellationToken = default)
    {
        var (html, finalUri) = await DownloadAsync(url, cancellationToken).ConfigureAwait(false);

        return new WebPageContent(
            Url: finalUri.AbsoluteUri,
            Title: HtmlTextExtractor.ExtractTitle(html),
            Description: HtmlTextExtractor.ExtractDescription(html),
            Text: Truncate(HtmlTextExtractor.ExtractText(html), MaxTextCharacters),
            Links: HtmlTextExtractor.ExtractLinks(html, finalUri, MaxLinks));
    }

    /// <summary>
    /// Downloads a page and returns only its readable text, without markup,
    /// scripts or styles.
    /// </summary>
    /// <param name="url">Absolute http or https URL of the page.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [KernelFunction("scrape_text")]
    [Description("Downloads an http or https page and returns only its readable text without markup, scripts or styles (at most 100000 characters).")]
    public async Task<string> ScrapeTextAsync(
        [Description("Absolute http or https URL of the page to scrape.")] string url,
        CancellationToken cancellationToken = default)
    {
        var (html, _) = await DownloadAsync(url, cancellationToken).ConfigureAwait(false);

        return Truncate(HtmlTextExtractor.ExtractText(html), MaxTextCharacters);
    }

    public void Dispose()
    {
        if (_ownsClient)
        {
            _httpClient.Dispose();
        }
    }

    private async Task<(string Html, Uri FinalUri)> DownloadAsync(string url, CancellationToken cancellationToken)
    {
        var uri = HttpUri.Parse(url);

        using var response = await _httpClient
            .GetAsync(uri, cancellationToken)
            .ConfigureAwait(false);

        response.EnsureSuccessStatusCode();

        var html = await response.Content
            .ReadAsStringAsync(cancellationToken)
            .ConfigureAwait(false);

        // Links must resolve against the final address, not against the requested one.
        var finalUri = response.RequestMessage?.RequestUri ?? uri;

        return (html, finalUri);
    }

    private static string Truncate(string text, int maxCharacters)
    {
        return text.Length <= maxCharacters ? text : text[..maxCharacters];
    }
}
