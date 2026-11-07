using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers local provider discovery: only local kinds are probed, an answering provider is offered
/// even when it reports no model, and nothing a provider does can escape as an exception.
/// </summary>
public sealed class LocalProviderDiscoveryServiceTests
{
    [Fact]
    public async Task DiscoverAsync_OnlyLocalKinds_AreProbed()
    {
        var catalog = new FakeCatalog(static profile => ModelCatalogResult.Success([], "ok"));

        var service = new LocalProviderDiscoveryService(catalog);

        await service.DiscoverAsync();

        var expected = ModelProviderDefaults.All
            .Where(static descriptor => descriptor.IsLocal)
            .Select(static descriptor => descriptor.Kind)
            .ToArray();

        Assert.Equal(expected, catalog.RequestedKinds);
        Assert.DoesNotContain(ModelProviderKind.OpenRouter, catalog.RequestedKinds);
        Assert.DoesNotContain(ModelProviderKind.OpenAiCompatible, catalog.RequestedKinds);
    }

    [Fact]
    public async Task DiscoverAsync_ReportsReachableProvider_WithItsModel()
    {
        var catalog = new FakeCatalog(static profile => profile.Kind == ModelProviderKind.Ollama
            ? ModelCatalogResult.Success([new ModelCatalogEntry("llama3:8b")], "http://localhost:11434/v1/models")
            : ModelCatalogResult.Failed(LlmConnectionFailureKind.NotReachable));

        var service = new LocalProviderDiscoveryService(catalog);

        var found = await service.DiscoverAsync();

        var suggestion = Assert.Single(found);
        Assert.Equal(ModelProviderKind.Ollama, suggestion.Kind);
        Assert.Equal(ModelProviderDefaults.OllamaEndpoint, suggestion.Endpoint);
        Assert.Equal("Providers.Ollama.Name", suggestion.DisplayNameKey);
        Assert.Equal(1, suggestion.ModelCount);
        Assert.Equal("llama3:8b", suggestion.SuggestedModel);
    }

    [Fact]
    public async Task DiscoverAsync_OffersProvider_ThatReportsNoModel()
    {
        var catalog = new FakeCatalog(static profile => profile.Kind == ModelProviderKind.LmStudio
            ? ModelCatalogResult.Success([])
            : ModelCatalogResult.Failed(LlmConnectionFailureKind.NotReachable));

        var service = new LocalProviderDiscoveryService(catalog);

        var found = await service.DiscoverAsync();

        var suggestion = Assert.Single(found);
        Assert.Equal(ModelProviderKind.LmStudio, suggestion.Kind);
        Assert.Equal(0, suggestion.ModelCount);
        Assert.Null(suggestion.SuggestedModel);
    }

    [Fact]
    public async Task DiscoverAsync_ReturnsEmpty_WhenNothingAnswers()
    {
        var catalog = new FakeCatalog(static _ => ModelCatalogResult.Failed(LlmConnectionFailureKind.NotReachable));

        var service = new LocalProviderDiscoveryService(catalog);

        Assert.Empty(await service.DiscoverAsync());
    }

    [Fact]
    public async Task DiscoverAsync_SwallowsThrownException()
    {
        var catalog = new FakeCatalog(profile => throw new InvalidOperationException("boom: " + profile.Kind));

        var service = new LocalProviderDiscoveryService(catalog);

        Assert.Empty(await service.DiscoverAsync());
    }

    [Fact]
    public async Task DiscoverAsync_KeepsWorkingProvider_WhenAnotherThrows()
    {
        var catalog = new FakeCatalog(profile => profile.Kind == ModelProviderKind.Ollama
            ? ModelCatalogResult.Success([new ModelCatalogEntry("llama3:8b")])
            : throw new InvalidOperationException("boom"));

        var service = new LocalProviderDiscoveryService(catalog);

        var suggestion = Assert.Single(await service.DiscoverAsync());
        Assert.Equal(ModelProviderKind.Ollama, suggestion.Kind);
    }

    [Fact]
    public void Candidates_AreTheLocalDescriptors()
    {
        var service = new LocalProviderDiscoveryService(new FakeCatalog(static _ => ModelCatalogResult.Success([])));

        Assert.Equal(
            [ModelProviderKind.LmStudio, ModelProviderKind.Ollama],
            service.Candidates.Select(static descriptor => descriptor.Kind));
    }

    /// <summary>Catalog stub that answers per kind and records what was asked for.</summary>
    private sealed class FakeCatalog : IModelCatalogService
    {
        private readonly Func<ModelProviderProfile, ModelCatalogResult> _answer;
        private readonly List<ModelProviderKind> _requestedKinds = [];

        public FakeCatalog(Func<ModelProviderProfile, ModelCatalogResult> answer) => _answer = answer;

        public IReadOnlyList<ModelProviderKind> RequestedKinds => _requestedKinds;

        public Task<ModelCatalogResult> GetModelsAsync(CancellationToken cancellationToken = default)
            => GetModelsAsync(profile: null, cancellationToken);

        public Task<ModelCatalogResult> GetModelsAsync(
            ModelProviderProfile? profile,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(profile);

            lock (_requestedKinds)
            {
                _requestedKinds.Add(profile.Kind);
            }

            return Task.FromResult(_answer(profile));
        }
    }
}
