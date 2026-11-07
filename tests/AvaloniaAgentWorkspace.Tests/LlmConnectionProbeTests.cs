using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Verifies that the startup probe classifies every answer of the configured service correctly,
/// because the chat page decides from that classification whether it stays usable.
/// </summary>
public sealed class LlmConnectionProbeTests
{
    [Fact]
    public async Task ProbeAsync_SuccessfulAnswer_IsReachable()
    {
        var probe = CreateProbe(HttpStatusCode.OK);

        var result = await probe.ProbeAsync();

        Assert.True(result.IsReachable);
        Assert.Equal(LlmConnectionFailureKind.None, result.Failure);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task ProbeAsync_RejectedKey_IsUnauthorized(HttpStatusCode statusCode)
    {
        var probe = CreateProbe(statusCode);

        var result = await probe.ProbeAsync();

        Assert.False(result.IsReachable);
        Assert.Equal(LlmConnectionFailureKind.Unauthorized, result.Failure);
        Assert.Equal((int)statusCode, result.StatusCode);
    }

    [Fact]
    public async Task ProbeAsync_MissingRoute_IsNotFound()
    {
        var probe = CreateProbe(HttpStatusCode.NotFound);

        var result = await probe.ProbeAsync();

        Assert.False(result.IsReachable);
        Assert.Equal(LlmConnectionFailureKind.NotFound, result.Failure);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task ProbeAsync_ServerError_IsUnexpected()
    {
        var probe = CreateProbe(HttpStatusCode.InternalServerError);

        var result = await probe.ProbeAsync();

        Assert.False(result.IsReachable);
        Assert.Equal(LlmConnectionFailureKind.Unexpected, result.Failure);
        Assert.Equal(500, result.StatusCode);
    }

    [Fact]
    public async Task ProbeAsync_ConnectionRefused_IsNotReachable()
    {
        var probe = CreateProbe((request, token) => throw new HttpRequestException("Connection refused"));

        var result = await probe.ProbeAsync();

        Assert.False(result.IsReachable);
        Assert.Equal(LlmConnectionFailureKind.NotReachable, result.Failure);
    }

    [Fact]
    public async Task ProbeAsync_SilentEndpoint_IsTimeout()
    {
        var probe = CreateProbe(
            async (request, token) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(5), token).ConfigureAwait(false);
                return new HttpResponseMessage(HttpStatusCode.OK);
            },
            probeTimeout: TimeSpan.FromMilliseconds(50));

        var result = await probe.ProbeAsync();

        Assert.False(result.IsReachable);
        Assert.Equal(LlmConnectionFailureKind.Timeout, result.Failure);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("localhost:1234")]
    [InlineData("ftp://localhost/models")]
    public async Task ProbeAsync_UnusableEndpoint_IsNotReachable(string endpoint)
    {
        var probe = CreateProbe(HttpStatusCode.OK, configure: settings => settings.LlmEndpoint = endpoint);

        var result = await probe.ProbeAsync();

        Assert.False(result.IsReachable);
        Assert.Equal(LlmConnectionFailureKind.NotReachable, result.Failure);
        Assert.False(string.IsNullOrWhiteSpace(result.Detail));
    }

    [Fact]
    public async Task ProbeAsync_BaseEndpoint_RequestsModelsRoute()
    {
        Uri? requested = null;
        var probe = CreateProbe(
            (request, token) =>
            {
                requested = request.RequestUri;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            });

        await probe.ProbeAsync();

        Assert.Equal(new Uri("http://localhost:1234/v1/models"), requested);
    }

    [Fact]
    public async Task ProbeAsync_EndpointWithModelsRoute_DoesNotDuplicateIt()
    {
        Uri? requested = null;
        var probe = CreateProbe(
            (request, token) =>
            {
                requested = request.RequestUri;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            },
            configure: settings => settings.LlmEndpoint = "http://localhost:1234/v1/models");

        await probe.ProbeAsync();

        Assert.Equal(new Uri("http://localhost:1234/v1/models"), requested);
    }

    [Fact]
    public async Task ProbeAsync_SendsApiKeyAsBearerToken()
    {
        AuthenticationHeaderValue? authorization = null;
        var probe = CreateProbe(
            (request, token) =>
            {
                authorization = request.Headers.Authorization;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            },
            configure: settings => settings.LlmApiKey = "secret-key");

        await probe.ProbeAsync();

        Assert.NotNull(authorization);
        Assert.Equal("Bearer", authorization!.Scheme);
        Assert.Equal("secret-key", authorization.Parameter);
    }

    [Fact]
    public async Task ProbeAsync_UnknownEndpoint_IsReportedInResult()
    {
        var probe = CreateProbe(HttpStatusCode.OK, configure: settings => settings.LlmEndpoint = "http://localhost:4321/v1");

        var result = await probe.ProbeAsync();

        Assert.Equal("http://localhost:4321/v1/models", result.Endpoint);
    }

    private static LlmConnectionProbe CreateProbe(
        HttpStatusCode statusCode,
        Action<AppSettings>? configure = null,
        TimeSpan? probeTimeout = null)
        => CreateProbe((_, _) => Task.FromResult(new HttpResponseMessage(statusCode)), configure, probeTimeout);

    private static LlmConnectionProbe CreateProbe(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond,
        Action<AppSettings>? configure = null,
        TimeSpan? probeTimeout = null)
    {
        var settings = new AppSettings();
        configure?.Invoke(settings);

        return new LlmConnectionProbe(
            new FakeSettingsService(settings),
            new HttpClient(new StubHandler(respond)),
            logger: null,
            probeTimeout: probeTimeout);
    }

    private sealed class FakeSettingsService(AppSettings settings) : IAppSettingsService
    {
        public AppSettings Current { get; } = settings;

        public string SettingsPath => "settings.json";

        public void Load()
        {
        }

        public void Save()
        {
        }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => respond(request, cancellationToken);
    }
}
