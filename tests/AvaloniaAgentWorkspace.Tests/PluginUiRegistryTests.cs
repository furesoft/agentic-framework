using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Plugins.Ui;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class PluginUiRegistryTests
{
    [Fact]
    public void Register_AddsPagesOfThePlugin()
    {
        var registry = new PluginUiRegistry();
        var plugin = new FakeUiPlugin("com.example.weather", Page("weather"));

        var added = registry.Register(plugin);

        Assert.Single(added);
        Assert.Equal("weather", added[0].NavigationKey);
        Assert.Equal("com.example.weather", added[0].PluginId);
        Assert.Same(added[0], Assert.Single(registry.Pages));
    }

    [Fact]
    public void Register_RaisesPagesChanged()
    {
        var registry = new PluginUiRegistry();
        var raised = 0;
        registry.PagesChanged += (_, _) => raised++;

        registry.Register(new FakeUiPlugin("com.example.weather", Page("weather")));

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Register_WithoutViews_DoesNotRaisePagesChanged()
    {
        var registry = new PluginUiRegistry();
        var raised = 0;
        registry.PagesChanged += (_, _) => raised++;

        var added = registry.Register(new FakeUiPlugin("com.example.empty"));

        Assert.Empty(added);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void Register_ReplacesPagesOfTheSamePlugin()
    {
        var registry = new PluginUiRegistry();
        var plugin = new FakeUiPlugin("com.example.weather", Page("weather"));

        registry.Register(plugin);
        registry.Register(plugin);

        Assert.Single(registry.Pages);
    }

    [Fact]
    public void Register_IgnoresNavigationKeyTakenByAnotherPlugin()
    {
        var registry = new PluginUiRegistry();
        registry.Register(new FakeUiPlugin("com.example.first", Page("shared")));

        var added = registry.Register(new FakeUiPlugin("com.example.second", Page("shared")));

        Assert.Empty(added);
        Assert.Equal("com.example.first", Assert.Single(registry.Pages).PluginId);
    }

    [Fact]
    public void Pages_AreOrderedBySortOrder()
    {
        var registry = new PluginUiRegistry();
        var late = Page("late");
        late.SortOrder = 10;
        var early = Page("early");
        early.SortOrder = 5;

        registry.Register(new FakeUiPlugin("com.example.weather", late, early));

        Assert.Equal(["early", "late"], registry.Pages.Select(page => page.NavigationKey));
    }

    [Fact]
    public void Pages_FallsBackToNavigationKeyWhenTitleIsEmpty()
    {
        var registry = new PluginUiRegistry();

        registry.Register(new FakeUiPlugin("com.example.weather", Page("weather")));

        Assert.Equal("weather", Assert.Single(registry.Pages).Title);
    }

    [Fact]
    public void Register_Null_Throws()
    {
        var registry = new PluginUiRegistry();

        Assert.Throws<ArgumentNullException>(() => registry.Register(null!));
    }

    [Fact]
    public void Unregister_RemovesOnlyPagesOfThatPlugin()
    {
        var registry = new PluginUiRegistry();
        registry.Register(new FakeUiPlugin("com.example.first", Page("first")));
        registry.Register(new FakeUiPlugin("com.example.second", Page("second")));

        var removed = registry.Unregister("com.example.first");

        Assert.Single(removed);
        Assert.Equal("second", Assert.Single(registry.Pages).NavigationKey);
    }

    [Fact]
    public void Unregister_UnknownPlugin_ReturnsEmpty()
    {
        var registry = new PluginUiRegistry();
        registry.Register(new FakeUiPlugin("com.example.first", Page("first")));

        var removed = registry.Unregister("com.example.unknown");

        Assert.Empty(removed);
        Assert.Single(registry.Pages);
    }

    [Fact]
    public void Unregister_BlankPluginId_Throws()
    {
        var registry = new PluginUiRegistry();

        Assert.Throws<ArgumentException>(() => registry.Unregister("  "));
    }

    [Fact]
    public void Clear_RemovesAllPages()
    {
        var registry = new PluginUiRegistry();
        registry.Register(new FakeUiPlugin("com.example.first", Page("first")));

        registry.Clear();

        Assert.Empty(registry.Pages);
    }

    private static PluginViewContribution Page(string navigationKey) =>
        new(navigationKey, typeof(object));

    private sealed class FakeUiPlugin(string id, params PluginViewContribution[] views) : IUiPlugin
    {
        public string Id { get; } = id;

        public string Name => Id;

        public string? Version => "1.0.0";

        public string? Author => null;

        public string? Description => null;

        public IReadOnlyList<PluginViewContribution> Views { get; } = views;
    }
}
