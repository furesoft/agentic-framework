using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class GitHubReleaseNotesClientTests
{
    private const string RepositoryUrl = "https://github.com/furesoft/agentic-framework";

    [Fact]
    public async Task GetReleaseNotesAsync_UsesVersionTagAndReturnsMarkdownBody()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            Assert.Equal(
                "https://api.github.com/repos/furesoft/agentic-framework/releases/tags/v1.2.3",
                request.RequestUri?.AbsoluteUri);
            return Task.FromResult(JsonResponse("""{"tag_name":"v1.2.3","body":"## Changes\n\n- Fixes"}"""));
        });
        using var httpClient = new HttpClient(handler);
        var client = new GitHubReleaseNotesClient(httpClient, RepositoryUrl);

        var notes = await client.GetReleaseNotesAsync("1.2.3");

        Assert.Equal("## Changes\n\n- Fixes", notes);
    }

    [Fact]
    public async Task GetReleaseNotesAsync_DoesNotDuplicateVersionPrefix()
    {
        var handler = new StubHttpMessageHandler((request, _) =>
        {
            Assert.EndsWith("/releases/tags/v1.2.3", request.RequestUri?.AbsoluteUri);
            return Task.FromResult(JsonResponse("""{"tag_name":"v1.2.3","body":"Notes"}"""));
        });
        using var httpClient = new HttpClient(handler);
        var client = new GitHubReleaseNotesClient(httpClient, RepositoryUrl);

        var notes = await client.GetReleaseNotesAsync("v1.2.3");

        Assert.Equal("Notes", notes);
    }

    [Fact]
    public async Task GetReleaseNotesAsync_ReturnsNullWhenReleaseHasNoBody()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse("""{"tag_name":"v1.2.3","body":""}""")));
        using var httpClient = new HttpClient(handler);
        var client = new GitHubReleaseNotesClient(httpClient, RepositoryUrl);

        var notes = await client.GetReleaseNotesAsync("1.2.3");

        Assert.Null(notes);
    }

    [Fact]
    public async Task GetReleaseNotesAsync_RejectsResponseForDifferentTag()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(JsonResponse("""{"tag_name":"v1.2.2","body":"Wrong release"}""")));
        using var httpClient = new HttpClient(handler);
        var client = new GitHubReleaseNotesClient(httpClient, RepositoryUrl);

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(
            () => client.GetReleaseNotesAsync("1.2.3"));
    }

    [Fact]
    public async Task GetReleaseNotesAsync_PropagatesHttpFailure()
    {
        var handler = new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden)));
        using var httpClient = new HttpClient(handler);
        var client = new GitHubReleaseNotesClient(httpClient, RepositoryUrl);

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.GetReleaseNotesAsync("1.2.3"));

        Assert.Equal(HttpStatusCode.Forbidden, exception.StatusCode);
    }

    private static HttpResponseMessage JsonResponse(string json)
        => new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => send(request, cancellationToken);
    }
}
