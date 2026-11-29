using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class AgentSelfConfigurationTests
{
    [Fact]
    public void FieldCatalog_RegisterAddsFieldThatPluginCanReadAndWrite()
    {
        var catalog = new AgentConfigFieldCatalog();
        catalog.Register(new AgentConfigField(
            "customField",
            "customField",
            true,
            static agent => agent.Description,
            static (agent, value) => agent.Description = value));

        Assert.True(catalog.TryGet("customField", out var field));
        Assert.NotNull(field);
        Assert.Equal("customField", field!.JsonName);
    }

    [Fact]
    public void ProposeChange_RejectsInvalidTemperature()
    {
        var agent = CreateAgent();
        var setup = CreatePlugin(agent);

        var result = setup.Plugin.ProposeChange("temperature", "3");

        Assert.Equal("AgentConfig.InvalidTemperature", result);
    }

    [Fact]
    public async Task ApplyChange_PersistsOnlyAfterApproval()
    {
        var agent = CreateAgent();
        var setup = CreatePlugin(agent);
        setup.Dialog.Approved = true;

        var result = await setup.Plugin.ApplyChangeAsync("""{"name":"Renamed"}""");

        Assert.Equal("AgentConfig.Applied", result);
        Assert.Equal("Renamed", setup.Store.Load()[0].Name);
    }

    [Fact]
    public async Task ApplyChange_LeavesAgentUnchangedAfterRejection()
    {
        var agent = CreateAgent();
        var setup = CreatePlugin(agent);
        setup.Dialog.Approved = false;

        var result = await setup.Plugin.ApplyChangeAsync("""{"temperature":"0.2"}""");

        Assert.Equal("AgentConfig.Rejected", result);
        Assert.Equal(0.7, setup.Store.Load()[0].Temperature);
    }

    [Fact]
    public async Task ApplyChange_RejectsUnknownPluginName()
    {
        var agent = CreateAgent();
        var setup = CreatePlugin(agent);

        var result = await setup.Plugin.ApplyChangeAsync("""{"enabledPlugins":"UnknownPlugin"}""");

        Assert.Equal("AgentConfig.UnknownPlugins", result);
        Assert.Empty(setup.Store.Load()[0].EnabledPlugins);
    }

    private static PluginSetup CreatePlugin(AgentConfig agent)
    {
        var store = new MemoryAgentStore([agent]);
        var context = new AgentSelfConfigContext();
        context.BeginScope(agent, "session-1").Dispose();
        context.BeginScope(agent, "session-1");
        var dialog = new TestDialog();
        var changeLog = new AgentConfigChangeLog();
        var plugin = new AgentConfigPlugin(
            store,
            context,
            dialog,
            changeLog,
            new EchoLocalization(),
            new AgentConfigFieldCatalog(),
            () => ["Time", "FileIO"]);
        return new PluginSetup(plugin, store, dialog);
    }

    private static AgentConfig CreateAgent() => new()
    {
        Id = "agent-1",
        Name = "Original",
        SystemPrompt = "Answer.",
        Temperature = 0.7,
        EnabledPlugins = [],
    };

    private sealed record PluginSetup(
        AgentConfigPlugin Plugin,
        MemoryAgentStore Store,
        TestDialog Dialog);

    private sealed class MemoryAgentStore : IAgentConfigStore
    {
        private IReadOnlyList<AgentConfig> _agents;

        public MemoryAgentStore(IReadOnlyList<AgentConfig> agents) => _agents = agents;

        public event EventHandler? AgentsChanged;
        public string StorePath => "memory";
        public bool StoreExists => true;
        public IReadOnlyList<AgentConfig> Load() => _agents;

        public void Save(IReadOnlyList<AgentConfig> agents)
        {
            _agents = agents;
            AgentsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class TestDialog : IAgentSelfConfigDialogService
    {
        public bool Approved { get; set; }

        public Task<AgentConfigChangeSelection> ShowAsync(
            AgentConfigChangeRequest request,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new AgentConfigChangeSelection(Approved));
    }

    private sealed class EchoLocalization : ILocalizationService
    {
        public string this[string key] => key;
        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;
        public IReadOnlyList<CultureInfo> AvailableCultures => [CultureInfo.InvariantCulture];
        public event PropertyChangedEventHandler? PropertyChanged;
        public event EventHandler<CultureChangedEventArgs>? CultureChanged;
        public void SetCulture(string cultureName) { }
        public void SetCulture(CultureInfo culture) { }
        public string Get(string key, params object?[] arguments)
            => arguments.Length == 0 ? key : string.Format(CultureInfo.InvariantCulture, key, arguments);
    }
}
