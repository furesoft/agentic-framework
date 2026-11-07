using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Marketplace;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Verifies the ecosystem gate of the plugin marketplace: a package may only appear when it is
/// related to the Semantic Kernel or declares the agentic-framework tag.
/// </summary>
public sealed class PluginPackageRelevanceTests
{
    [Theory]
    [InlineData("semantickernel")]
    [InlineData("SemanticKernel")]
    [InlineData("semantic-kernel")]
    [InlineData("semantic_kernel")]
    [InlineData("semantickernel.plugin")]
    public void IsRelevant_WithSemanticKernelTag_ReturnsTrue(string tag)
    {
        var package = CreatePackage("Some.Package", tags: [tag]);

        Assert.True(PluginPackageRelevance.IsRelevant(package));
    }

    [Theory]
    [InlineData("agentic-framework")]
    [InlineData("Agentic.Framework")]
    [InlineData("AGENTIC-FRAMEWORK")]
    [InlineData("agenticframework")]
    public void IsRelevant_WithAgenticFrameworkTag_ReturnsTrue(string tag)
    {
        var package = CreatePackage("Some.Package", tags: [tag]);

        Assert.True(PluginPackageRelevance.IsRelevant(package));
    }

    [Fact]
    public void IsRelevant_WithSemanticKernelInPackageId_ReturnsTrue()
    {
        var package = CreatePackage("SemanticKernel.Plugins.MsGraph");

        Assert.True(PluginPackageRelevance.IsRelevant(package));
    }

    [Fact]
    public void IsRelevant_WithSemanticKernelInDescription_ReturnsTrue()
    {
        var package = CreatePackage("Contoso.Tools", description: "A plugin for Semantic Kernel agents.");

        Assert.True(PluginPackageRelevance.IsRelevant(package));
    }

    [Theory]
    [InlineData("Newtonsoft.Json", "json")]
    [InlineData("Serilog.Sinks.File", "logging")]
    [InlineData("AutoMapper", null)]
    public void IsRelevant_WithUnrelatedPackage_ReturnsFalse(string packageId, string? tag)
    {
        IEnumerable<string>? tags = tag is null ? null : [tag];
        var package = CreatePackage(packageId, description: "A general purpose library.", tags: tags);

        Assert.False(PluginPackageRelevance.IsRelevant(package));
    }

    [Fact]
    public void IsRelevant_WithNullPackage_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PluginPackageRelevance.IsRelevant(null!));
    }

    [Fact]
    public void Filter_KeepsRelevantPackagesInFeedOrder()
    {
        NuGetPluginPackage[] packages =
        [
            CreatePackage("Unrelated.One", tags: ["json"]),
            CreatePackage("SemanticKernel.Plugins.A"),
            CreatePackage("Unrelated.Two", tags: ["logging"]),
            CreatePackage("Contoso.Agent", tags: [PluginPackageRelevance.AgenticFrameworkTag]),
            CreatePackage("SemanticKernel.Plugins.B"),
        ];

        var filtered = PluginPackageRelevance.Filter(packages);

        Assert.Equal(
            ["SemanticKernel.Plugins.A", "Contoso.Agent", "SemanticKernel.Plugins.B"],
            filtered.Select(package => package.PackageId));
    }

    [Fact]
    public void Filter_WithNullCollection_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PluginPackageRelevance.Filter(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ResolveSearchTerms_WithBlankQuery_ReturnsBrowsingQueries(string? query)
    {
        var terms = PluginPackageRelevance.ResolveSearchTerms(query);

        Assert.Equal(PluginPackageRelevance.BrowsingQueries, terms);
        Assert.Contains(PluginPackageRelevance.SemanticKernelTag, terms);
        Assert.Contains(PluginPackageRelevance.AgenticFrameworkTag, terms);
    }

    [Fact]
    public void ResolveSearchTerms_WithQuery_ReturnsTrimmedQueryOnly()
    {
        var terms = PluginPackageRelevance.ResolveSearchTerms("  SemanticKernel.Plugins  ");

        Assert.Equal(["SemanticKernel.Plugins"], terms);
    }

    private static NuGetPluginPackage CreatePackage(
        string packageId,
        string? description = null,
        IEnumerable<string>? tags = null) =>
        new()
        {
            PackageId = packageId,
            Version = "1.0.0",
            Description = description,
            Tags = tags?.ToArray() ?? [],
        };
}
