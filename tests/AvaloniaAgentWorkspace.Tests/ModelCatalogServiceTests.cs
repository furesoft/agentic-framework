using System;
using System.Collections.Generic;
using System.Linq;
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
/// Verifies that the model catalog reports what every supported provider answers and that no
/// answer can break the application: an empty listing, an error status, a malformed body and a
/// silent server all end in a result object, never in an exception.
/// </summary>
public sealed class ModelCatalogServiceTests
{
    private const string LmStudioPayload = """
        {
          "object": "list",
          "data": [
            { "id": "qwen2.5-coder-7b-instruct", "object": "model", "owned_by": "organization_owner" },
            { "id": "llama-3.2-3b-instruct", "object": "model", "owned_by": "organization_owner" }
          ]
        }
        """;

    private const string OllamaPayload = """
        {
          "object": "list",
          "data": [
            { "id": "llama3.1:8b", "object": "model", "owned_by": "library" },
            { "id": "phi3:latest", "object": "model", "owned_by": "library" }
          ]
        }
        """;

    private const string OpenRouterPayload = """
        {
          "data": [
            {
              "id": "anthropic/claude-3.5-sonnet",
              "name": "Anthropic: Claude 3.5 Sonnet",
              "context_length": 200000,
              "pricing": { "prompt": "0.000003", "completion": "0.000015", "request": "0" }
            },
            {
              "id": "openai/gpt-4o-mini",
              "name": "OpenAI: GPT-4o mini",
              "context_length": 128000,
              "pricing": { "prompt": "0.00000015", "completion": "0.0000006" }
            }
          ]
        }
        """;

    [Theory]
    [InlineData(LmStudioPayload, 2)]
    [InlineData(OllamaPayload, 2)]
    [InlineData(OpenRouterPayload, 2)]
    public async Task GetModelsAsync_ProviderListing_ReturnsModels(string payload, int expected)
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Models.Count);
        Assert.All(result.Models, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Id)));
    }

    [Fact]
    public async Task GetModelsAsync_LmStudioListing_IsSortedAndKeepsOwner()
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, LmStudioPayload));

        var result = await catalog.GetModelsAsync();

        Assert.Equal(
            new[] { "llama-3.2-3b-instruct", "qwen2.5-coder-7b-instruct" },
            result.Models.Select(entry => entry.Id));
        Assert.Equal("organization_owner", result.Models[0].OwnedBy);
    }

    [Fact]
    public async Task GetModelsAsync_OpenRouterListing_UsesReportedNameAsCaption()
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, OpenRouterPayload));

        var result = await catalog.GetModelsAsync(OpenRouterProfile());

        var sonnet = Assert.Single(result.Models, entry => entry.Id == "anthropic/claude-3.5-sonnet");
        Assert.Equal("Anthropic: Claude 3.5 Sonnet", sonnet.Caption);
    }

    [Fact]
    public async Task GetModelsAsync_OpenRouterListing_ReportsPublishedPrices()
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, OpenRouterPayload));

        var result = await catalog.GetModelsAsync(OpenRouterProfile());

        var sonnet = Assert.Single(result.Models, entry => entry.Id == "anthropic/claude-3.5-sonnet");
        Assert.True(sonnet.HasKnownCost);
        Assert.Equal(0.000003m, sonnet.Pricing!.PromptPerToken);
        Assert.Equal(0.000015m, sonnet.Pricing.CompletionPerToken);
        Assert.Equal(0m, sonnet.Pricing.RequestPerToken);
        Assert.Equal(200000, sonnet.ContextLength);

        // 1 000 prompt tokens + 500 completion tokens at the prices above.
        Assert.Equal(0.0105m, sonnet.Pricing.EstimateCost(1000, 500));
    }

    [Fact]
    public async Task GetModelsAsync_OpenRouterMetadata_ReportsCapabilities()
    {
        const string payload = """
            {
              "data": [
                {
                  "id": "vendor/vision-thinker",
                  "architecture": { "input_modalities": [ "text", "image" ] },
                  "supported_parameters": [ "temperature", "tools", "reasoning" ]
                },
                {
                  "id": "vendor/plain-text",
                  "architecture": { "input_modalities": [ "text" ] },
                  "supported_parameters": [ "temperature" ]
                }
              ]
            }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync(OpenRouterProfile());

        var thinker = Assert.Single(result.Models, entry => entry.Id == "vendor/vision-thinker");
        Assert.True(thinker.Capabilities!.IsReported);
        Assert.True(thinker.SupportsVision);
        Assert.True(thinker.SupportsReasoning);
        Assert.True(thinker.SupportsToolCalling);

        // "Reported but empty" stays authoritative and is not replaced by the name heuristic.
        var plain = Assert.Single(result.Models, entry => entry.Id == "vendor/plain-text");
        Assert.True(plain.Capabilities!.IsReported);
        Assert.False(plain.SupportsVision);
        Assert.False(plain.SupportsReasoning);
        Assert.False(plain.SupportsToolCalling);
    }

    [Fact]
    public async Task GetModelsAsync_LmStudioNativeType_ReportsVision()
    {
        const string payload = """
            {
              "data": [
                { "id": "qwen/qwen2-vl-7b", "type": "vlm" },
                { "id": "qwen/qwen2.5-coder-7b", "type": "llm" }
              ]
            }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync();

        var vision = Assert.Single(result.Models, entry => entry.Id == "qwen/qwen2-vl-7b");
        Assert.True(vision.Capabilities!.IsReported);
        Assert.True(vision.SupportsVision);

        var text = Assert.Single(result.Models, entry => entry.Id == "qwen/qwen2.5-coder-7b");
        Assert.True(text.Capabilities!.IsReported);
        Assert.False(text.SupportsVision);
    }

    [Fact]
    public async Task GetModelsAsync_OllamaCapabilityArray_IsRead()
    {
        const string payload = """
            {
              "models": [
                { "name": "qwen3:8b", "capabilities": [ "completion", "tools", "thinking" ] },
                { "name": "llava:latest", "capabilities": [ "completion", "vision" ] }
              ]
            }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync();

        var thinking = Assert.Single(result.Models, entry => entry.Id == "qwen3:8b");
        Assert.True(thinking.Capabilities!.IsReported);
        Assert.True(thinking.SupportsReasoning);
        Assert.True(thinking.SupportsToolCalling);
        Assert.False(thinking.SupportsVision);

        var vision = Assert.Single(result.Models, entry => entry.Id == "llava:latest");
        Assert.True(vision.SupportsVision);
    }

    [Fact]
    public async Task GetModelsAsync_WithoutCapabilityFields_KeepsCapabilitiesUnknown()
    {
        const string payload = """
            {
              "data": [
                { "id": "deepseek-r1-distill-7b" },
                { "id": "some-random-model" }
              ]
            }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync();

        // The name is not interpreted: only a provider or database statement counts as reported.
        var reasoner = Assert.Single(result.Models, entry => entry.Id == "deepseek-r1-distill-7b");
        Assert.True(reasoner.Capabilities!.IsReported is false);
        Assert.False(reasoner.SupportsReasoning);

        var unknown = Assert.Single(result.Models, entry => entry.Id == "some-random-model");
        Assert.Equal(ModelCapabilities.Unknown, unknown.Capabilities);
        Assert.False(unknown.SupportsVision || unknown.SupportsReasoning || unknown.SupportsToolCalling);
    }

    [Fact]
    public async Task GetModelsAsync_PlainStringEntry_LeavesCapabilitiesUnknown()
    {
        const string payload = """
            [ "llava-llama3:8b" ]
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync();

        var model = Assert.Single(result.Models);
        Assert.False(model.SupportsVision);
        Assert.Equal(ModelCapabilities.Unknown, model.Capabilities);
    }

    [Fact]
    public async Task GetModelsAsync_ListingWithoutPrices_ReportsUnknownCost()
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, LmStudioPayload));

        var result = await catalog.GetModelsAsync();

        var model = result.Models[0];
        Assert.False(model.HasKnownCost);
        Assert.Null(model.Pricing);
        Assert.Null(model.ContextLength);
    }

    [Fact]
    public async Task GetModelsAsync_NumericPricing_IsAccepted()
    {
        const string payload = """
            { "data": [ { "id": "m", "pricing": { "prompt": 0.000002, "completion": 0.000004 } } ] }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync();

        var model = Assert.Single(result.Models);
        Assert.Equal(0.000002m, model.Pricing!.PromptPerToken);
    }

    [Fact]
    public async Task GetModelsAsync_EmptyPricingObject_IsTreatedAsUnknown()
    {
        const string payload = """
            { "data": [ { "id": "m", "pricing": { } } ] }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync();

        var model = Assert.Single(result.Models);
        Assert.False(model.HasKnownCost);
        Assert.Null(model.Pricing);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1000, 0)]
    [InlineData(0, 500)]
    public async Task EstimateCost_OnlyCountsKnownSides(int promptTokens, int completionTokens)
    {
        const string payload = """
            { "data": [ { "id": "m", "pricing": { "prompt": "0.001", "completion": "0.002" } } ] }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));
        var result = await catalog.GetModelsAsync();

        var pricing = result.Models[0].Pricing!;

        var expected = (promptTokens * 0.001m) + (completionTokens * 0.002m);
        Assert.Equal(expected, pricing.EstimateCost(promptTokens, completionTokens));
    }

    [Fact]
    public void EstimateCost_MissingOutputPrice_IsUnknownWhenOutputTokensAreBilled()
    {
        var pricing = new ModelPricing(PromptPerToken: 0.001m);

        Assert.Equal(0.001m, pricing.EstimateCost(1, 0));
        Assert.Null(pricing.EstimateCost(1, 1));
    }

    [Fact]
    public async Task GetModelsAsync_OllamaNativeListing_IsAccepted()
    {
        const string nativePayload = """
            { "models": [ { "name": "llama3.1:8b" }, { "name": "phi3:latest" } ] }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, nativePayload));

        var result = await catalog.GetModelsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(
            new[] { "llama3.1:8b", "phi3:latest" },
            result.Models.Select(entry => entry.Id));
    }

    [Fact]
    public async Task GetModelsAsync_DuplicateEntries_AreReportedOnce()
    {
        const string payload = """
            { "data": [ { "id": "phi3:latest" }, { "id": "PHI3:latest" }, { "id": "phi3:latest" } ] }
            """;

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload));

        var result = await catalog.GetModelsAsync();

        Assert.Single(result.Models);
    }

    [Fact]
    public async Task GetModelsAsync_EmptyListing_IsSuccessfulButEmpty()
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, """{ "object": "list", "data": [] }"""));

        var result = await catalog.GetModelsAsync();

        Assert.True(result.IsSuccess);
        Assert.True(result.IsEmpty);
        Assert.Empty(result.Models);
    }

    [Fact]
    public async Task GetModelsAsync_EmptyBody_IsSuccessfulButEmpty()
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, string.Empty));

        var result = await catalog.GetModelsAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Models);
    }

    [Fact]
    public async Task GetModelsAsync_MalformedBody_IsSuccessfulButEmpty()
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, "<html>not json</html>"));

        var result = await catalog.GetModelsAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Models);
    }

    [Fact]
    public async Task GetModelsAsync_UnknownShape_IsSuccessfulButEmpty()
    {
        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, """{ "result": "nope" }"""));

        var result = await catalog.GetModelsAsync();

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Models);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, LlmConnectionFailureKind.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden, LlmConnectionFailureKind.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound, LlmConnectionFailureKind.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError, LlmConnectionFailureKind.Unexpected)]
    public async Task GetModelsAsync_ErrorStatus_IsClassified(
        HttpStatusCode statusCode,
        LlmConnectionFailureKind expected)
    {
        var catalog = CreateCatalog(_ => Json(statusCode, string.Empty));

        var result = await catalog.GetModelsAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(expected, result.Failure);
        Assert.Empty(result.Models);
    }

    [Fact]
    public async Task GetModelsAsync_ConnectionRefused_IsNotReachable()
    {
        var catalog = CreateCatalog(_ => throw new HttpRequestException("Connection refused"));

        var result = await catalog.GetModelsAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(LlmConnectionFailureKind.NotReachable, result.Failure);
        Assert.Equal("Connection refused", result.Detail);
    }

    [Fact]
    public async Task GetModelsAsync_SilentEndpoint_IsTimeout()
    {
        var catalog = CreateCatalog(
            async (_, token) =>
            {
                await Task.Delay(TimeSpan.FromSeconds(5), token).ConfigureAwait(false);
                return Json(HttpStatusCode.OK, LmStudioPayload);
            },
            catalogTimeout: TimeSpan.FromMilliseconds(50));

        var result = await catalog.GetModelsAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(LlmConnectionFailureKind.Timeout, result.Failure);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("localhost:1234")]
    [InlineData("ftp://localhost/models")]
    public async Task GetModelsAsync_UnusableEndpoint_IsNotReachable(string endpoint)
    {
        var catalog = CreateCatalog(
            _ => Json(HttpStatusCode.OK, LmStudioPayload),
            configure: settings => settings.ResolveActiveProvider().Endpoint = endpoint);

        var result = await catalog.GetModelsAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(LlmConnectionFailureKind.NotReachable, result.Failure);
        Assert.False(string.IsNullOrWhiteSpace(result.Detail));
    }

    [Theory]
    [InlineData("http://localhost:1234/v1", "http://localhost:1234/v1/models")]
    [InlineData("http://localhost:1234/v1/", "http://localhost:1234/v1/models")]
    [InlineData("http://localhost:1234/v1/models", "http://localhost:1234/v1/models")]
    [InlineData("http://localhost:11434", "http://localhost:11434/models")]
    [InlineData("https://openrouter.ai/api/v1", "https://openrouter.ai/api/v1/models")]
    public async Task GetModelsAsync_BaseEndpoint_RequestsModelsRoute(
        string endpoint,
        string expected)
    {
        Uri? requested = null;
        var catalog = CreateCatalog(
            request =>
            {
                requested = request.RequestUri;
                return Json(HttpStatusCode.OK, LmStudioPayload);
            },
            configure: settings => settings.ResolveActiveProvider().Endpoint = endpoint);

        await catalog.GetModelsAsync();

        Assert.Equal(expected, requested?.ToString());
    }

    [Fact]
    public async Task GetModelsAsync_OpenRouterProfile_SendsKeyAndAttributionHeaders()
    {
        HttpRequestMessage? captured = null;
        var catalog = CreateCatalog(
            request =>
            {
                captured = request;
                return Json(HttpStatusCode.OK, OpenRouterPayload);
            });

        var result = await catalog.GetModelsAsync(OpenRouterProfile());

        Assert.True(result.IsSuccess);
        Assert.NotNull(captured);
        Assert.Equal("Bearer", captured!.Headers.Authorization?.Scheme);
        Assert.Equal("or-key", captured.Headers.Authorization?.Parameter);
        Assert.True(captured.Headers.TryGetValues("X-Title", out var titleValues));
        Assert.Contains("Avalonia Agent Workspace", titleValues!);
        Assert.True(captured.Headers.TryGetValues("HTTP-Referer", out _));
    }

    [Fact]
    public async Task GetModelsAsync_LocalProfile_StillSendsPlaceholderKey()
    {
        HttpRequestMessage? captured = null;
        var catalog = CreateCatalog(
            request =>
            {
                captured = request;
                return Json(HttpStatusCode.OK, LmStudioPayload);
            });

        await catalog.GetModelsAsync();

        Assert.NotNull(captured);
        Assert.Equal("Bearer", captured!.Headers.Authorization?.Scheme);
        Assert.Equal(ModelProviderDefaults.For(ModelProviderKind.LmStudio).PlaceholderApiKey, captured.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task GetModelsAsync_NoProfile_UsesActiveProfile()
    {
        var catalog = CreateCatalog(
            _ => Json(HttpStatusCode.OK, LmStudioPayload),
            configure: settings =>
            {
                var profile = settings.ResolveActiveProvider();
                profile.Endpoint = "http://localhost:4321/v1";
            });

        var result = await catalog.GetModelsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal("http://localhost:4321/v1/models", result.Endpoint);
    }

    [Fact]
    public async Task GetModelsAsync_EditedProfile_IsQueriedInsteadOfActiveOne()
    {
        Uri? requested = null;
        var catalog = CreateCatalog(
            request =>
            {
                requested = request.RequestUri;
                return Json(HttpStatusCode.OK, OllamaPayload);
            });

        var profile = new ModelProviderProfile
        {
            Kind = ModelProviderKind.Ollama,
            Endpoint = "http://localhost:11434/v1",
        };

        var result = await catalog.GetModelsAsync(profile);

        Assert.True(result.IsSuccess);
        Assert.Equal("http://localhost:11434/v1/models", requested?.ToString());
    }

    [Fact]
    public async Task GetModelsAsync_ProviderReportsNothing_FillsEntryFromSnapshot()
    {
        var metadata = new FakeMetadataSource(new ModelMetadata(
            "llama-3.2-3b-instruct",
            "Llama 3.2 3B Instruct",
            new ModelCapabilities(ModelCapability.ToolCalling | ModelCapability.Vision, IsReported: true),
            ContextLength: 131072,
            OutputLength: 4096,
            Pricing: new ModelPricing(0.000003m, 0.000015m)));

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, LmStudioPayload), metadata: metadata);

        var result = await catalog.GetModelsAsync();

        var model = Assert.Single(result.Models, entry => entry.Id == "llama-3.2-3b-instruct");
        Assert.Equal("Llama 3.2 3B Instruct", model.Caption);
        Assert.True(model.SupportsToolCalling);
        Assert.True(model.SupportsVision);
        Assert.False(model.SupportsReasoning);
        Assert.Equal(131072, model.ContextLength);
        Assert.Equal(4096, model.OutputLength);
        Assert.True(model.HasKnownCost);
        Assert.Equal("131.1K", model.ContextLabel);
        Assert.Equal("$3.00 / $15.00", model.PriceLabel);
    }

    [Fact]
    public async Task GetModelsAsync_ProviderReportsCapabilities_KeepsProviderFlags()
    {
        const string payload = """
            {
              "data": [
                { "id": "llama-3.2-3b-instruct", "supported_parameters": [ "reasoning" ] }
              ]
            }
            """;

        var metadata = new FakeMetadataSource(new ModelMetadata(
            "llama-3.2-3b-instruct",
            null,
            new ModelCapabilities(ModelCapability.Vision, IsReported: true),
            ContextLength: 131072,
            OutputLength: null,
            Pricing: null));

        var catalog = CreateCatalog(_ => Json(HttpStatusCode.OK, payload), metadata: metadata);

        var result = await catalog.GetModelsAsync();

        var model = Assert.Single(result.Models);
        Assert.True(model.SupportsReasoning);

        // The provider said nothing about vision, so the snapshot may fill that gap; but its
        // capability statement as a whole is not overruled.
        Assert.False(model.SupportsVision);
        Assert.Equal(131072, model.ContextLength);
        Assert.Null(model.PriceLabel);
    }

    [Fact]
    public void ModelCatalogEntry_Labels_UseCompactUnitsAndReferencePrices()
    {
        var entry = new ModelCatalogEntry(
            "some-model",
            ContextLength: 1_048_576,
            Pricing: new ModelPricing(0.000003m, 0.000015m));

        Assert.Equal("1.05M", entry.ContextLabel);
        Assert.Equal("$3.00 / $15.00", entry.PriceLabel);
        Assert.True(entry.HasContextLabel && entry.HasPriceLabel);

        var unknown = new ModelCatalogEntry("bare-model");

        Assert.Null(unknown.ContextLabel);
        Assert.Null(unknown.PriceLabel);
        Assert.False(unknown.HasContextLabel || unknown.HasPriceLabel);
    }

    [Fact]
    public void ModelCatalogEntry_FormatCount_UsesUnitSuffixes()
    {
        Assert.Equal("512", ModelCatalogEntry.FormatCount(512));
        Assert.Equal("8.19K", ModelCatalogEntry.FormatCount(8192));
        Assert.Equal("128K", ModelCatalogEntry.FormatCount(128000));
        Assert.Equal("1M", ModelCatalogEntry.FormatCount(1_000_000));
    }

    private static HttpResponseMessage Json(HttpStatusCode statusCode, string payload)
        => new(statusCode)
        {
            Content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json"),
        };

    private static ModelProviderProfile OpenRouterProfile() => new()
    {
        Kind = ModelProviderKind.OpenRouter,
        Endpoint = ModelProviderDefaults.OpenRouterEndpoint,
        Model = "anthropic/claude-3.5-sonnet",
        ApiKey = "or-key",
    };

    private static ModelCatalogService CreateCatalog(
        Func<HttpRequestMessage, HttpResponseMessage> respond,
        Action<AppSettings>? configure = null,
        TimeSpan? catalogTimeout = null,
        IModelMetadataSource? metadata = null)
        => CreateCatalog((request, _) => Task.FromResult(respond(request)), configure, catalogTimeout, metadata);

    private static ModelCatalogService CreateCatalog(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond,
        Action<AppSettings>? configure = null,
        TimeSpan? catalogTimeout = null,
        IModelMetadataSource? metadata = null)
    {
        var settings = new AppSettings();
        settings.EnsureProviderProfiles();
        configure?.Invoke(settings);

        return new ModelCatalogService(
            new FakeSettingsService(settings),
            new HttpClient(new StubHandler(respond)),
            logger: null,
            catalogTimeout: catalogTimeout,
            metadata: metadata);
    }

    /// <summary>Answers lookups from a fixed set of entries, as the cached snapshot would.</summary>
    private sealed class FakeMetadataSource(params ModelMetadata[] entries) : IModelMetadataSource
    {
        private readonly Dictionary<string, ModelMetadata> _entries = entries
            .ToDictionary(entry => entry.Id, StringComparer.OrdinalIgnoreCase);

        public Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(_entries.Count > 0);

        public ModelMetadata? Find(string? modelId)
            => modelId is null ? null : _entries.GetValueOrDefault(modelId);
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
