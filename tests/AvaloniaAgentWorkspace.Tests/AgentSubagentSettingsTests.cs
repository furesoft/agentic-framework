using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the delegation settings of an agent: the limits, stale targets and the rule that an agent
/// without a granted target never sees the delegation tools.
/// </summary>
public sealed class AgentSubagentSettingsTests
{
    [Fact]
    public void Validate_AcceptsTheDefaults()
    {
        var agent = new AgentConfig();

        Assert.Empty(AgentSubagentValidator.Validate(agent, ["other"]));
    }

    [Fact]
    public void Validate_ReportsADepthAboveTheLimit()
    {
        var agent = new AgentConfig { MaxSubagentDepth = SubagentLimits.MaxDepth + 1 };

        var issue = Assert.Single(AgentSubagentValidator.Validate(agent));

        Assert.Equal("maxSubagentDepth", issue.Field);
        Assert.Equal("AgentEditor.Subagent.DepthInvalid", issue.MessageKey);
        Assert.Equal(SubagentLimits.MaxDepth.ToString(), issue.Arguments[0]?.ToString());
    }

    [Fact]
    public void Validate_ReportsANegativeDepth()
    {
        var agent = new AgentConfig { MaxSubagentDepth = -1 };

        Assert.Contains(
            AgentSubagentValidator.Validate(agent),
            issue => issue.Field == "maxSubagentDepth");
    }

    [Fact]
    public void Validate_ReportsABudgetBelowOne()
    {
        var agent = new AgentConfig { MaxSubagentsPerAnswer = 0 };

        var issue = Assert.Single(AgentSubagentValidator.Validate(agent));

        Assert.Equal("maxSubagentsPerAnswer", issue.Field);
        Assert.Equal("AgentEditor.Subagent.BudgetInvalid", issue.MessageKey);
    }

    [Fact]
    public void Validate_ReportsATimeoutOutsideTheRange()
    {
        var agent = new AgentConfig { SubagentTimeoutSeconds = SubagentLimits.MaxTimeoutSeconds + 1 };

        var issue = Assert.Single(AgentSubagentValidator.Validate(agent));

        Assert.Equal("subagentTimeoutSeconds", issue.Field);
        Assert.Equal("AgentEditor.Subagent.TimeoutInvalid", issue.MessageKey);
    }

    [Fact]
    public void Validate_ReportsGrantedTargetsThatNoLongerExist()
    {
        var agent = new AgentConfig { AllowedSubagentIds = ["known", "gone"] };

        var issue = Assert.Single(AgentSubagentValidator.Validate(agent, ["known"]));

        Assert.Equal("allowedSubagentIds", issue.Field);
        Assert.Equal("gone", issue.Arguments[0]?.ToString());
    }

    [Fact]
    public void Validate_SkipsTheTargetCheckWithoutKnownAgents()
    {
        var agent = new AgentConfig { AllowedSubagentIds = ["anything"] };

        Assert.Empty(AgentSubagentValidator.Validate(agent, []));
    }

    [Fact]
    public void AllowsDelegation_RequiresAGrantedTarget()
    {
        Assert.False(SubagentLimits.AllowsDelegation(null));
        Assert.False(SubagentLimits.AllowsDelegation(new AgentConfig()));
        Assert.True(SubagentLimits.AllowsDelegation(
            new AgentConfig { AllowedSubagentIds = ["target"] }));
    }

    [Fact]
    public void Selector_KeepsEveryPluginWithoutAnAgent()
        => Assert.True(AgentFunctionSelector.IsPluginVisible("SubAgent", null));

    [Fact]
    public void Selector_HidesDelegationWithoutAGrantedTarget()
    {
        var agent = new AgentConfig();

        Assert.False(AgentFunctionSelector.IsPluginVisible("SubAgent", agent));
        Assert.True(AgentFunctionSelector.IsPluginVisible("Time", agent));
    }

    [Fact]
    public void Selector_ShowsDelegationOnceATargetIsGranted()
    {
        var agent = new AgentConfig { AllowedSubagentIds = ["target"] };

        Assert.True(AgentFunctionSelector.IsPluginVisible("SubAgent", agent));
    }

    [Fact]
    public void Selector_RespectsTheEnabledPluginList()
    {
        var agent = new AgentConfig
        {
            AllowedSubagentIds = ["target"],
            EnabledPlugins = ["Time"],
        };

        Assert.True(AgentFunctionSelector.IsPluginVisible("Time", agent));
        Assert.False(AgentFunctionSelector.IsPluginVisible("SubAgent", agent));
    }

    [Fact]
    public void Selector_ComparesPluginNamesCaseInsensitively()
    {
        var agent = new AgentConfig { AllowedSubagentIds = ["target"] };

        Assert.True(AgentFunctionSelector.IsPluginVisible("subagent", agent));
    }

    [Fact]
    public void AgentConfig_DefaultsMatchTheDocumentedLimits()
    {
        var agent = new AgentConfig();

        Assert.Equal(2, agent.MaxSubagentDepth);
        Assert.Equal(5, agent.MaxSubagentsPerAnswer);
        Assert.Equal(120, agent.SubagentTimeoutSeconds);
        Assert.Empty(agent.AllowedSubagentIds);
    }
}