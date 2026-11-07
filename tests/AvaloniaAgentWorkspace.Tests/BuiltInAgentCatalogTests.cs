using System.Linq;
using AvaloniaAgentWorkspace.Core.Agents;
using AvaloniaAgentWorkspace.Core.Localization;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class BuiltInAgentCatalogTests
{
    [Fact]
    public void All_ContainsTheKnownAgents()
    {
        var ids = BuiltInAgentCatalog.All.Select(definition => definition.Id).ToArray();

        Assert.Contains(BuiltInAgentCatalog.GeneralId, ids);
        Assert.Contains(BuiltInAgentCatalog.AdaptiveCardId, ids);
        Assert.Contains(BuiltInAgentCatalog.MarkdownId, ids);
        Assert.Contains(BuiltInAgentCatalog.PromptOptimizerId, ids);
    }

    [Fact]
    public void All_PromptOptimizerIsTheLeastCreativeAgent()
    {
        var optimizer = BuiltInAgentCatalog.Find(BuiltInAgentCatalog.PromptOptimizerId);
        var mostCreative = BuiltInAgentCatalog.All.Max(definition => definition.Temperature);

        Assert.NotNull(optimizer);
        // Rewriting must not invent requirements, so the optimizer stays below every other template.
        Assert.True(optimizer!.Temperature < mostCreative);
        Assert.InRange(optimizer.Temperature, 0d, 0.5d);
    }

    [Fact]
    public void All_IdentifiersAreUnique()
    {
        var ids = BuiltInAgentCatalog.All.Select(definition => definition.Id).ToArray();

        Assert.Equal(ids.Length, ids.Distinct().Count());
    }

    [Fact]
    public void All_LocalizationKeysAreSet()
    {
        foreach (var definition in BuiltInAgentCatalog.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(definition.NameKey));
            Assert.False(string.IsNullOrWhiteSpace(definition.DescriptionKey));
            Assert.False(string.IsNullOrWhiteSpace(definition.PromptKey));
        }
    }

    [Fact]
    public void All_TemperatureIsInRange()
    {
        foreach (var definition in BuiltInAgentCatalog.All)
        {
            Assert.InRange(definition.Temperature, 0d, 2d);
        }
    }

    [Fact]
    public void All_LocalizationKeysResolveInEveryCatalog()
    {
        // The catalog stores keys, not texts: a renamed or forgotten key would only surface in the UI.
        var service = new LocalizationService(new LocalizationOptions());

        foreach (var culture in service.AvailableCultures)
        {
            var catalog = service.GetCatalog(culture.Name);

            foreach (var definition in BuiltInAgentCatalog.All)
            {
                foreach (var key in new[] { definition.NameKey, definition.DescriptionKey, definition.PromptKey })
                {
                    Assert.True(catalog.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value),
                        $"Culture '{culture.Name}' has no text for key '{key}'.");
                }
            }
        }
    }

    [Theory]
    [InlineData(BuiltInAgentCatalog.GeneralId)]
    [InlineData(BuiltInAgentCatalog.AdaptiveCardId)]
    [InlineData(BuiltInAgentCatalog.MarkdownId)]
    [InlineData(BuiltInAgentCatalog.PromptOptimizerId)]
    public void Find_ReturnsDefinitionForKnownId(string id)
    {
        var definition = BuiltInAgentCatalog.Find(id);

        Assert.NotNull(definition);
        Assert.Equal(id, definition!.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("unknown")]
    public void Find_ReturnsNullForUnknownId(string? id)
    {
        Assert.Null(BuiltInAgentCatalog.Find(id));
    }
}
