using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class PluginContractTests
{
    private const string ContractNamespace = "AvaloniaAgentWorkspace.Core.Plugins.Contracts";

    [Fact]
    public void ContractNamespace_ExposesAllContracts()
    {
        var contractTypes = GetContractTypes();

        Assert.Contains(typeof(IAgentWorkspacePlugin), contractTypes);
        Assert.Contains(typeof(IAgentPlugin), contractTypes);
        Assert.Contains(typeof(IUiPlugin), contractTypes);
        Assert.Contains(typeof(PluginViewContribution), contractTypes);
    }

    [Theory]
    [InlineData(typeof(IAgentWorkspacePlugin))]
    [InlineData(typeof(IAgentPlugin))]
    [InlineData(typeof(IUiPlugin))]
    [InlineData(typeof(PluginViewContribution))]
    public void Contract_DoesNotReferenceAvaloniaTypes(Type contractType)
    {
        var offending = GetReferencedTypes(contractType)
            .Where(IsUiFrameworkType)
            .Select(type => type.FullName)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        Assert.Empty(offending);
    }

    [Fact]
    public void AgentPlugin_InheritsBaseContract()
    {
        Assert.True(typeof(IAgentWorkspacePlugin).IsAssignableFrom(typeof(IAgentPlugin)));
    }

    [Fact]
    public void UiPlugin_InheritsBaseContract()
    {
        Assert.True(typeof(IAgentWorkspacePlugin).IsAssignableFrom(typeof(IUiPlugin)));
    }

    [Fact]
    public void CombinedPlugin_SatisfiesBothContracts()
    {
        var plugin = new CombinedPlugin();

        Assert.IsAssignableFrom<IAgentWorkspacePlugin>(plugin);
        Assert.IsAssignableFrom<IAgentPlugin>(plugin);
        Assert.IsAssignableFrom<IUiPlugin>(plugin);
        Assert.Same(plugin, plugin.AgentFunctions);
        Assert.Single(plugin.Views);
    }

    [Fact]
    public void AgentOnlyPlugin_ExposesMetadata()
    {
        IAgentWorkspacePlugin plugin = new AgentOnlyPlugin();

        Assert.Equal("com.example.agent", plugin.Id);
        Assert.Equal("Agent only", plugin.Name);
        Assert.Equal("1.0.0", plugin.Version);
        Assert.Null(plugin.Author);
        Assert.Null(plugin.Description);
    }

    [Fact]
    public void UiOnlyPlugin_IsNotAnAgentPlugin()
    {
        var plugin = new UiOnlyPlugin();

        Assert.IsAssignableFrom<IUiPlugin>(plugin);
        Assert.IsNotAssignableFrom<IAgentPlugin>(plugin);
    }

    [Fact]
    public void ViewContribution_StoresRequiredValues()
    {
        var contribution = new PluginViewContribution("weather.page", typeof(AgentOnlyPlugin));

        Assert.Equal("weather.page", contribution.NavigationKey);
        Assert.Equal(typeof(AgentOnlyPlugin), contribution.ViewModelType);
    }

    [Fact]
    public void ViewContribution_DefaultsToEmptyOptionalValues()
    {
        var contribution = new PluginViewContribution("weather.page", typeof(AgentOnlyPlugin));

        Assert.Equal(string.Empty, contribution.Title);
        Assert.Null(contribution.IconKey);
        Assert.Null(contribution.Description);
        Assert.Equal(0, contribution.SortOrder);
    }

    [Fact]
    public void ViewContribution_StoresOptionalValues()
    {
        var contribution = new PluginViewContribution("weather.page", typeof(AgentOnlyPlugin))
        {
            Title = "Weather",
            IconKey = "WeatherIcon",
            Description = "Shows the forecast",
            SortOrder = 5,
        };

        Assert.Equal("Weather", contribution.Title);
        Assert.Equal("WeatherIcon", contribution.IconKey);
        Assert.Equal("Shows the forecast", contribution.Description);
        Assert.Equal(5, contribution.SortOrder);
    }

    [Fact]
    public void ViewContribution_NullNavigationKey_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(
            () => new PluginViewContribution(null!, typeof(AgentOnlyPlugin)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ViewContribution_BlankNavigationKey_Throws(string navigationKey)
    {
        Assert.Throws<ArgumentException>(
            () => new PluginViewContribution(navigationKey, typeof(AgentOnlyPlugin)));
    }

    [Fact]
    public void ViewContribution_NullViewModelType_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new PluginViewContribution("weather.page", null!));
    }

    private static Type[] GetContractTypes()
    {
        return typeof(IAgentWorkspacePlugin).Assembly
            .GetTypes()
            .Where(type => type.IsPublic && string.Equals(type.Namespace, ContractNamespace, StringComparison.Ordinal))
            .ToArray();
    }

    private static IEnumerable<Type> GetReferencedTypes(Type type)
    {
        foreach (var baseContract in type.GetInterfaces())
        {
            foreach (var referenced in Expand(baseContract))
            {
                yield return referenced;
            }
        }

        foreach (var property in type.GetProperties())
        {
            foreach (var referenced in Expand(property.PropertyType))
            {
                yield return referenced;
            }
        }

        foreach (var method in type.GetMethods())
        {
            foreach (var referenced in Expand(method.ReturnType))
            {
                yield return referenced;
            }

            foreach (var parameter in method.GetParameters())
            {
                foreach (var referenced in Expand(parameter.ParameterType))
                {
                    yield return referenced;
                }
            }
        }
    }

    private static IEnumerable<Type> Expand(Type type)
    {
        yield return type;

        if (type.HasElementType && type.GetElementType() is { } elementType)
        {
            foreach (var referenced in Expand(elementType))
            {
                yield return referenced;
            }
        }

        if (!type.IsGenericType)
        {
            yield break;
        }

        foreach (var argument in type.GetGenericArguments())
        {
            foreach (var referenced in Expand(argument))
            {
                yield return referenced;
            }
        }
    }

    private static bool IsUiFrameworkType(Type type)
    {
        if (type.IsGenericParameter || type.Assembly.GetName().Name is not { } assemblyName)
        {
            return false;
        }

        // "Avalonia", "Avalonia.Base", "Avalonia.Controls", ... but not "AvaloniaAgentWorkspace.*".
        return string.Equals(assemblyName, "Avalonia", StringComparison.Ordinal)
            || assemblyName.StartsWith("Avalonia.", StringComparison.Ordinal);
    }

    private sealed class AgentOnlyPlugin : IAgentPlugin
    {
        public string Id => "com.example.agent";

        public string Name => "Agent only";

        public string? Version => "1.0.0";

        public string? Author => null;

        public string? Description => null;

        public object AgentFunctions => this;
    }

    private sealed class UiOnlyPlugin : IUiPlugin
    {
        public string Id => "com.example.ui";

        public string Name => "UI only";

        public string? Version => null;

        public string? Author => null;

        public string? Description => null;

        public IReadOnlyList<PluginViewContribution> Views =>
            [new PluginViewContribution("ui.page", typeof(UiOnlyPlugin))];
    }

    private sealed class CombinedPlugin : IAgentPlugin, IUiPlugin
    {
        public string Id => "com.example.combined";

        public string Name => "Combined";

        public string? Version => "2.0.0";

        public string? Author => "Example";

        public string? Description => "Contributes functions and a page";

        public object AgentFunctions => this;

        public IReadOnlyList<PluginViewContribution> Views =>
            [new PluginViewContribution("combined.page", typeof(CombinedPlugin))];
    }
}
