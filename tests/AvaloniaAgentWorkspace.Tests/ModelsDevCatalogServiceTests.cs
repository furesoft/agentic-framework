using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Verifies the local <c>models.dev</c> snapshot the model list is enriched from: the shape of both
/// published files is read, ids of local servers still find their vendor entry, and a missing or
/// broken snapshot degrades to "nothing known" instead of an exception.
/// </summary>
[SuppressMessage(
    "Reliability",
    "CA2007:Consider calling ConfigureAwait on the awaited task",
    Justification = "Test code; no synchronization context to lose.")]
public sealed class ModelsDevCatalogServiceTests
{
    private const string ProvidersPayload = """
        {
          "anthropic": {
            "models": {
              "claude-3-5-sonnet": {
                "id": "claude-3-5-sonnet",
                "name": "Claude 3.5 Sonnet",
                "tool_call": true,
                "reasoning": false,
                "attachment": true,
                "limit": { "context": 200000, "output": 8192 },
                "cost": { "input": 3, "output": 15 }
              }
            }
          },
          "ollama": {
            "models": {
              "llama3.1:8b": {
                "id": "llama3.1:8b",
                "name": "Llama 3.1 8B",
                "tool_call": true,
                "limit": { "context": 131072 },
                "cost": { "input": 0, "output": 0 }
              }
            }
          }
        }
        """;

    private const string FlatPayload = """
        {
          "gpt-4o-mini": {
            "id": "gpt-4o-mini",
            "name": "GPT-4o mini",
            "tool_call": true,
            "modalities": { "input": [ "text", "image" ] },
            "limit": { "context": 128000, "output": 16384 }
          }
        }
        """;

    [Fact]
    public void Parse_ProviderListing_ReadsCapabilitiesLimitsAndPrices()
    {
        var index = ModelsDevCatalogService.Parse(ProvidersPayload);

        Assert.True(index.TryGetValue("claude35sonnet", out var sonnet));
        Assert.NotNull(sonnet);
        Assert.Equal("Claude 3.5 Sonnet", sonnet.Name);
        Assert.Equal(200000, sonnet.ContextLength);
        Assert.Equal(8192, sonnet.OutputLength);
        Assert.True(sonnet.EffectiveCapabilities.SupportsToolCalling);
        Assert.True(sonnet.EffectiveCapabilities.SupportsVision);
        Assert.False(sonnet.EffectiveCapabilities.SupportsReasoning);

        // The source publishes amounts per million tokens; ModelPricing stores amounts per token.
        Assert.Equal(0.000003m, sonnet.Pricing!.PromptPerToken);
        Assert.Equal(0.000015m, sonnet.Pricing.CompletionPerToken);
    }

    [Fact]
    public void Parse_FlatListing_IsReadToo()
    {
        var index = ModelsDevCatalogService.Parse(FlatPayload);

        Assert.True(index.TryGetValue("gpt4omini", out var mini));
        Assert.NotNull(mini);
        Assert.Equal(128000, mini.ContextLength);
        Assert.Equal(16384, mini.OutputLength);
        Assert.True(mini.EffectiveCapabilities.SupportsVision);
    }

    [Fact]
    public void Parse_InvalidPayload_ReturnsEmptyIndex()
    {
        Assert.Empty(ModelsDevCatalogService.Parse("not json"));
        Assert.Empty(ModelsDevCatalogService.Parse("[]"));
        Assert.Empty(ModelsDevCatalogService.Parse(string.Empty));
    }

    [Fact]
    public async Task Find_LocalServerId_FindsVendorEntryByTailSegment()
    {
        using var service = CreateService(ProvidersPayload);

        await service.RefreshAsync();

        // A local server reports the bare name, the snapshot keeps it under a provider suffix.
        var metadata = service.Find("llama3.1:8b");

        Assert.NotNull(metadata);
        Assert.Equal(131072, metadata.ContextLength);
        Assert.True(metadata.EffectiveCapabilities.SupportsToolCalling);
    }

    [Fact]
    public async Task Find_UnknownModel_ReturnsNull()
    {
        using var service = CreateService(ProvidersPayload);

        await service.RefreshAsync();

        Assert.Null(service.Find("completely-unknown-model"));
        Assert.Null(service.Find(null));
        Assert.Null(service.Find("   "));
    }

    [Fact]
    public async Task RefreshAsync_FirstCall_DownloadsAndCachesSnapshot()
    {
        var requests = 0;
        var cachePath = NewCachePath();

        using var service = CreateService(
            ProvidersPayload,
            cachePath,
            _ =>
            {
                requests++;
            });

        Assert.True(await service.RefreshAsync());
        Assert.Equal(1, requests);
        Assert.True(File.Exists(cachePath));

        // A second call within the freshness window must not hit the network again.
        Assert.True(await service.RefreshAsync());
        Assert.Equal(1, requests);

        File.Delete(cachePath);
    }

    [Fact]
    public async Task RefreshAsync_DownloadFails_KeepsExistingSnapshot()
    {
        var cachePath = NewCachePath();
        await File.WriteAllTextAsync(cachePath, ProvidersPayload);
        File.SetLastWriteTimeUtc(cachePath, DateTime.UtcNow.AddDays(-5));

        using var service = CreateService(
            payload: null,
            cachePath,
            statusCode: HttpStatusCode.InternalServerError);

        // The stale copy is readable, so the refresh reports success even though the download failed.
        Assert.True(await service.RefreshAsync());
        Assert.NotNull(service.Find("claude-3-5-sonnet"));

        File.Delete(cachePath);
    }

    [Fact]
    public async Task RefreshAsync_WithoutAnySource_ReportsFailureAndFindAnswersNull()
    {
        using var service = CreateService(
            payload: null,
            NewCachePath(),
            statusCode: HttpStatusCode.InternalServerError);

        Assert.False(await service.RefreshAsync());
        Assert.Null(service.Find("claude-3-5-sonnet"));
    }

    private static string NewCachePath()
        => Path.Combine(Path.GetTempPath(), $"models-dev-{Guid.NewGuid():N}.json");

    private static ModelsDevCatalogService CreateService(
        string? payload,
        string? cachePath = null,
        Action<HttpRequestMessage>? onRequest = null,
        HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var settings = new AppSettings();
        var handler = new StubHandler(request =>
        {
            onRequest?.Invoke(request);

            if (payload is null)
            {
                return Task.FromResult(new HttpResponseMessage(statusCode));
            }

            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json"),
            });
        });

        return new ModelsDevCatalogService(
            new FakeSettingsService(settings),
            new HttpClient(handler),
            cacheFilePath: cachePath ?? NewCachePath());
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

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => respond(request);
    }
}
