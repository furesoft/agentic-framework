using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Guards the plugin-agent contract: a provider has to be composable through MEF, and the contract
/// must stay free of UI framework and Semantic Kernel types so a plugin can implement it without the
/// host.
/// </summary>
public sealed class PluginAgentContractTests
{
    [Fact]
    public void Provider_IsComposableThroughMef()
    {
        using var container = new CompositionContainer(
            new AssemblyCatalog(typeof(PluginAgentContractTests).Assembly));

        var providers = container.GetExportedValues<IPluginAgentProvider>().ToList();

        var provider = Assert.Single(providers);
        Assert.Equal("test.agents", provider.Id);
    }

    [Fact]
    public async Task Provider_ReturnsItsDefinitions()
    {
        var provider = new FakeProvider();

        var agents = await provider.GetAgentsAsync(new PluginAgentContext());

        var agent = Assert.Single(agents);
        Assert.Equal("book", agent.Id);
        Assert.Null(agent.FunctionNames);
        Assert.Equal(PluginAgentContextStrategy.OnDemand, agent.ContextStrategy);
    }

    [Fact]
    public void Provider_CanAnnounceNewAgents()
    {
        var provider = new FakeProvider();
        var raised = 0;
        provider.AgentsChanged += (_, _) => raised++;

        provider.RaiseAgentsChanged();

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Definition_UsesLimitsFriendlyDefaults()
    {
        var definition = new PluginAgentDefinition("id", "Name", null, "Prompt");

        Assert.Null(definition.FunctionNames);
        Assert.Equal(0, definition.SortOrder);
        Assert.Equal(PluginAgentContextStrategy.OnDemand, definition.ContextStrategy);
    }

    [Fact]
    public void DataQuery_CarriesTheOptionalParts()
    {
        var query = new PluginDataQuery("search", SearchTerm: "buch", Limit: 3);

        Assert.Equal(8, new PluginAgentFunction("search", PluginAgentFunctionRole.Search).DefaultLimit);
        Assert.Equal(400, new PluginAgentFunction("search", PluginAgentFunctionRole.Search).SnippetLength);
        Assert.Equal(3, query.Limit);
    }

    [Fact]
    public void Contracts_ReferenceNoUiOrKernelTypes()
    {
        var contractAssembly = typeof(IPluginAgentProvider).Assembly;
        var contracts = contractAssembly
            .GetTypes()
            .Where(type => type.IsPublic && type.Namespace == typeof(IPluginAgentProvider).Namespace);

        foreach (var type in contracts)
        {
            foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                foreach (var referenced in ReferencedTypes(member))
                {
                    Assert.False(
                        IsForbidden(referenced),
                        $"{type.Name}.{member.Name} references {referenced.FullName}, which the contract must not expose.");
                }
            }
        }
    }

    [Fact]
    public void CoreAssembly_DoesNotReferenceAvalonia()
    {
        var referenced = typeof(IPluginAgentProvider).Assembly
            .GetReferencedAssemblies()
            .Select(static assembly => assembly.Name ?? string.Empty);

        Assert.DoesNotContain(referenced, name => name.StartsWith("Avalonia", StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<Type> ReferencedTypes(MemberInfo member) => member switch
    {
        PropertyInfo property => [property.PropertyType],
        FieldInfo field => [field.FieldType],
        MethodInfo method => method.GetParameters()
            .Select(static parameter => parameter.ParameterType)
            .Append(method.ReturnType),
        ConstructorInfo constructor => constructor.GetParameters().Select(static parameter => parameter.ParameterType),
        _ => [],
    };

    private static bool IsForbidden(Type type)
    {
        var candidate = type.IsGenericType ? type.GetGenericArguments() : [type];

        return candidate.Any(static item =>
            item.Namespace is { } ns
                && (ns.StartsWith("Avalonia.", StringComparison.Ordinal)
                || ns.StartsWith("Microsoft.SemanticKernel", StringComparison.Ordinal)
                    || ns.StartsWith("AvaloniaAgentWorkspace.App", StringComparison.Ordinal)
                    || ns.StartsWith("AvaloniaAgentWorkspace.Telegram", StringComparison.Ordinal)));
    }

    [Export(typeof(IPluginAgentProvider))]
    private sealed class FakeProvider : IPluginAgentProvider
    {
        public string Id => "test.agents";

        public string Name => "Test agents";

        public string? Version => "1.0.0";

        public string? Author => null;

        public string? Description => null;

        public event EventHandler? AgentsChanged;

        public Task<IReadOnlyList<PluginAgentDefinition>> GetAgentsAsync(
            PluginAgentContext context,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<PluginAgentDefinition>>(
            [
                new PluginAgentDefinition("book", "Buch", "Ein Buch", "Antworte über das Buch."),
            ]);

        public void RaiseAgentsChanged() => AgentsChanged?.Invoke(this, EventArgs.Empty);
    }
}