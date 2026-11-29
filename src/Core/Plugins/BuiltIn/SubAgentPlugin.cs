using System;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

public sealed class SubAgentPlugin
{
    public const string PluginName = "SubAgent";

    private readonly ISubagentService _service;
    private readonly IAgentSelfConfigContext _context;
    public SubAgentPlugin(
        ISubagentService service,
        IAgentSelfConfigContext context)
    {
        _service = service;
        _context = context;
    }

    [KernelFunction("list_subagents")]
    [Description("Lists the subagents that the currently selected agent is allowed to delegate work to.")]
    public Task<string> ListSubagentsAsync(CancellationToken cancellationToken = default)
    {
        var caller = _context.CurrentAgent;
        if (caller is null)
            return Task.FromResult("{}");

        var available = _service.GetAvailable(caller);
        var payload = available.Select(agent => new
        {
            id = agent.Id,
            name = agent.Name,
            description = agent.Description,
        });
        return Task.FromResult(JsonSerializer.Serialize(payload));
    }

    [KernelFunction("run_subagent")]
    [Description("Delegates a focused task to another allowed agent and returns its result.")]
    public async Task<string> RunSubagentAsync(
        [Description("The id returned by list_subagents.")] string agentId,
        [Description("The focused task for the subagent.")] string task,
        CancellationToken cancellationToken = default)
    {
        var caller = _context.CurrentAgent;
        if (caller is null)
            return "{}";
        if (string.IsNullOrWhiteSpace(agentId) || string.IsNullOrWhiteSpace(task))
            return "{}";

        var result = await _service.RunAsync(new SubagentRequest(
            caller,
            agentId.Trim(),
            task.Trim(),
            Depth: 1,
            ParentMessage: null,
            ApprovalContext: null),
            progress: SubagentRunScope.Progress,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return JsonSerializer.Serialize(new
        {
            status = result.Status.ToString(),
            summary = result.Summary,
            result = result.EndText,
            durationMilliseconds = (long)result.Duration.TotalMilliseconds,
        });
    }
}
