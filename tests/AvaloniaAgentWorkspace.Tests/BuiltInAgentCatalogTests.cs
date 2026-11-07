using System.Linq;
using AvaloniaAgentWorkspace.Core.Agents;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class BuiltInAgentCatalogTests
{
    [Fact]
    public void All_ContainsTheThreeKnownAgents()
    {
        var ids = BuiltInAgentCatalog.All.Select(definition => definition.Id).ToArray();

        Assert.Contains(BuiltInAgentCatalog.GeneralId, ids);
        Assert.Contains(BuiltInAgentCatalog.AdaptiveCardId, ids);
        Assert.Contains(BuiltInAgentCatalog.MarkdownId, ids);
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

    [Theory]
    [InlineData(BuiltInAgentCatalog.GeneralId)]
    [InlineData(BuiltInAgentCatalog.AdaptiveCardId)]
    [InlineData(BuiltInAgentCatalog.MarkdownId)]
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
