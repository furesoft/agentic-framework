using System;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Plugins.Security;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Tests for the helpers that validate and normalise package-declared custom capabilities.
/// </summary>
public sealed class PluginCustomPermissionsTests
{
    private static PluginCustomPermission Declaration(string id, string? displayName = "Anzeige") =>
        new(id, displayName!);

    [Theory]
    [InlineData("com.example.weather", "com.example.weather/alerts", true)]
    [InlineData("com.example.weather", "COM.EXAMPLE.WEATHER/Alerts", true)]
    [InlineData("com.example.weather", "com.example.weather", false)]
    [InlineData("com.example.weather", "com.example.weather/", false)]
    [InlineData("com.example.weather", "com.example.other/alerts", false)]
    [InlineData("com.example.weather", null, false)]
    [InlineData("", "com.example.weather/alerts", false)]
    public void BelongsTo_RequiresOwnNamespaceAndName(string pluginId, string? customId, bool expected)
    {
        Assert.Equal(expected, PluginCustomPermissions.BelongsTo(pluginId, customId));
    }

    [Fact]
    public void Validate_KeepsOwnDeclarationsAndNormalisesThem()
    {
        var valid = PluginCustomPermissions.Validate(
            "com.example.weather",
            [Declaration("  CoM.Example.Weather/Alerts  ", " Alerts ")],
            out var invalid);

        Assert.Empty(invalid);
        var declaration = Assert.Single(valid);
        Assert.Equal("com.example.weather/alerts", declaration.Id);
        Assert.Equal("Alerts", declaration.DisplayName);
    }

    [Fact]
    public void Validate_RejectsForeignDeclarations()
    {
        var valid = PluginCustomPermissions.Validate(
            "com.example.weather",
            [Declaration("com.example.other/alerts")],
            out var invalid);

        Assert.Empty(valid);
        Assert.Equal(["com.example.other/alerts"], invalid);
    }

    [Fact]
    public void Validate_CollapsesDuplicatesAndKeepsTheFirst()
    {
        var valid = PluginCustomPermissions.Validate(
            "com.example.weather",
            [
                Declaration("com.example.weather/alerts", "Erste"),
                Declaration("COM.EXAMPLE.WEATHER/ALERTS", "Zweite"),
            ],
            out var invalid);

        Assert.Empty(invalid);
        var declaration = Assert.Single(valid);
        Assert.Equal("Erste", declaration.DisplayName);
    }

    [Fact]
    public void Validate_FallsBackToTheShortNameWhenNoDisplayNameIsGiven()
    {
        var valid = PluginCustomPermissions.Validate(
            "com.example.weather",
            [Declaration("com.example.weather/alerts", displayName: "   ")],
            out _);

        Assert.Equal("alerts", Assert.Single(valid).DisplayName);
    }

    [Fact]
    public void Validate_NullDeclarations_ReturnsNothing()
    {
        var valid = PluginCustomPermissions.Validate("com.example.weather", null, out var invalid);

        Assert.Empty(valid);
        Assert.Empty(invalid);
    }

    [Fact]
    public void NormalizeSet_TrimsLowerCasesAndDeduplicates()
    {
        Assert.Equal(
            ["a/b", "c/d"],
            PluginCustomPermissions.NormalizeSet([" A/B ", "", "a/b", "C/D", "   "]));
    }

    [Fact]
    public void Missing_ListsUnapprovedIdsInRequirementOrder()
    {
        var missing = PluginCustomPermissions.Missing(
            ["com.example.weather/alerts"],
            ["com.example.weather/alerts", "com.example.weather/notify"]);

        Assert.Equal(["com.example.weather/notify"], missing);
    }

    [Fact]
    public void Covers_EmptyRequirement_IsAlwaysCovered()
    {
        Assert.True(PluginCustomPermissions.Covers(null, []));
        Assert.False(PluginCustomPermissions.Covers([], ["com.example.weather/alerts"]));
    }

    [Theory]
    [InlineData("com.example.weather/alerts", "alerts")]
    [InlineData("custom", "custom")]
    [InlineData(null, "")]
    public void NameOf_ReturnsTheShortName(string? customId, string expected)
    {
        Assert.Equal(expected, PluginCustomPermissions.NameOf(customId));
    }

    [Fact]
    public void NamespaceSeparator_IsSlash()
    {
        Assert.Equal('/', PluginCustomPermissions.NamespaceSeparator);
        Assert.Equal(string.Empty, PluginCustomPermissions.Normalize("  "));
    }
}
