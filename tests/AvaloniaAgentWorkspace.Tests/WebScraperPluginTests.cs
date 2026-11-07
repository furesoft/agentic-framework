using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class WebScraperPluginTests
{
    private const string PageUrl = "https://example.com/article";

    [Fact]
    public async Task ScrapePageAsync_ExtractsTitleAndDescription()
    {
        const string html = """
            <html>
              <head>
                <title>  Sample
                    page </title>
                <meta name="description" content="A short summary &amp; more.">
              </head>
              <body><p>Body text</p></body>
            </html>
            """;

        using var plugin = CreatePlugin(html);

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal(PageUrl, content.Url);
        Assert.Equal("Sample page", content.Title);
        Assert.Equal("A short summary & more.", content.Description);
    }

    [Fact]
    public async Task ScrapePageAsync_ReadsDescriptionRegardlessOfAttributeOrder()
    {
        const string html = """<html><head><meta content="Reversed order" name="DESCRIPTION"></head></html>""";

        using var plugin = CreatePlugin(html);

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal("Reversed order", content.Description);
    }

    [Fact]
    public async Task ScrapePageAsync_ReturnsNullTitleAndDescriptionWhenAbsent()
    {
        using var plugin = CreatePlugin("<html><body><p>Only text</p></body></html>");

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Null(content.Title);
        Assert.Null(content.Description);
    }

    [Fact]
    public async Task ScrapePageAsync_StripsScriptStyleAndComments()
    {
        const string html = """
            <html>
              <head><style>body { color: red; }</style></head>
              <body>
                <!-- hidden comment -->
                <script>var secret = 42;</script>
                <p>Visible text</p>
                <noscript>Enable JavaScript</noscript>
              </body>
            </html>
            """;

        using var plugin = CreatePlugin(html);

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal("Visible text", content.Text);
    }

    [Fact]
    public async Task ScrapePageAsync_KeepsBlockElementsOnSeparateLines()
    {
        const string html = "<div><h1>Heading</h1><p>First paragraph</p><p>Second paragraph</p></div>";

        using var plugin = CreatePlugin(html);

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal("Heading\nFirst paragraph\nSecond paragraph", content.Text);
    }

    [Fact]
    public async Task ScrapePageAsync_CollapsesWhitespaceAndDecodesEntities()
    {
        const string html = "<p>  A &amp; B \t\t&lt; C\n\n\n D&nbsp;E  </p>";

        using var plugin = CreatePlugin(html);

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal("A & B < C D E", content.Text);
    }

    [Fact]
    public async Task ScrapePageAsync_ResolvesRelativeLinksAndDropsUnsupportedOnes()
    {
        const string html = """
            <a href="/docs/intro">Intro</a>
            <a href="relative.html">Relative</a>
            <a href="https://other.example.com/page#section">External with fragment</a>
            <a href="#top">Anchor</a>
            <a href="mailto:someone@example.com">Mail</a>
            <a href="javascript:void(0)">Script</a>
            <a href="/docs/intro">Duplicate</a>
            """;

        using var plugin = CreatePlugin(html);

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal(
            [
                "https://example.com/docs/intro",
                "https://example.com/relative.html",
                "https://other.example.com/page",
            ],
            content.Links);
    }

    [Fact]
    public async Task ScrapePageAsync_StopsAtLinkLimit()
    {
        var html = string.Join(
            "\n",
            Enumerable.Range(0, WebScraperPlugin.MaxLinks + 50)
                .Select(index => $"<a href=\"https://example.com/{index}\">link</a>"));

        using var plugin = CreatePlugin(html);

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal(WebScraperPlugin.MaxLinks, content.Links.Count);
        Assert.Equal("https://example.com/0", content.Links[0]);
    }

    [Fact]
    public async Task ScrapePageAsync_TruncatesLongText()
    {
        var html = $"<p>{new string('a', WebScraperPlugin.MaxTextCharacters * 2)}</p>";

        using var plugin = CreatePlugin(html);

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal(WebScraperPlugin.MaxTextCharacters, content.Text.Length);
    }

    [Fact]
    public async Task ScrapePageAsync_UsesFinalUrlAfterRedirect()
    {
        using var plugin = CreatePlugin(
            "<p><a href=\"child\">Child</a></p>",
            finalUrl: "https://example.com/moved/page");

        var content = await plugin.ScrapePageAsync(PageUrl);

        Assert.Equal("https://example.com/moved/page", content.Url);
        Assert.Equal(["https://example.com/moved/child"], content.Links);
    }

    [Fact]
    public async Task ScrapeTextAsync_ReturnsOnlyText()
    {
        const string html = """
            <html>
              <head><title>Title</title></head>
              <body><a href="https://example.com/x">Link text</a><script>ignored()</script></body>
            </html>
            """;

        using var plugin = CreatePlugin(html);

        var text = await plugin.ScrapeTextAsync(PageUrl);

        Assert.Equal("Link text", text);
    }

    [Fact]
    public async Task ScrapePageAsync_ThrowsOnHttpError()
    {
        using var plugin = CreatePlugin("<p>Not found</p>", statusCode: HttpStatusCode.NotFound);

        await Assert.ThrowsAsync<HttpRequestException>(() => plugin.ScrapePageAsync(PageUrl));
    }

    [Theory]
    [InlineData("not-a-url")]
    [InlineData("file:///c:/windows/win.ini")]
    [InlineData("ftp://example.com/file")]
    [InlineData("")]
    public async Task ScrapePageAsync_RejectsUnsupportedUrls(string url)
    {
        using var plugin = CreatePlugin("<p>Never reached</p>");

        await Assert.ThrowsAsync<ArgumentException>(() => plugin.ScrapePageAsync(url));
    }

    private static WebScraperPlugin CreatePlugin(
        string html,
        HttpStatusCode statusCode = HttpStatusCode.OK,
        string? finalUrl = null)
    {
        return new WebScraperPlugin(new HttpClient(new StubHttpMessageHandler(html, statusCode, finalUrl)));
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly string _html;
        private readonly HttpStatusCode _statusCode;
        private readonly string? _finalUrl;

        public StubHttpMessageHandler(string html, HttpStatusCode statusCode, string? finalUrl)
        {
            _html = html;
            _statusCode = statusCode;
            _finalUrl = finalUrl;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var response = new HttpResponseMessage(_statusCode);

            if (_statusCode == HttpStatusCode.OK)
            {
                response.Content = new StringContent(_html, Encoding.UTF8, "text/html");
                response.RequestMessage = _finalUrl is null
                    ? request
                    : new HttpRequestMessage(HttpMethod.Get, new Uri(_finalUrl));
            }

            return Task.FromResult(response);
        }
    }
}
