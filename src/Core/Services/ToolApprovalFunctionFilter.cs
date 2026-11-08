using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Stops an automatically invoked tool call until the user decided about it.
/// </summary>
/// <remarks>
/// The mode travels in <see cref="ToolApprovalScope"/> instead of a field so two requests cannot
/// mix their levels. Outside a scope (a plugin test, a host without chat) the filter does nothing
/// and the call runs as before.
/// <para>
/// A denied call is not an error for the model: the filter answers with a failed
/// <see cref="FunctionResult"/> instead of terminating the whole request, so the assistant can
/// explain what it could not do.
/// </para>
/// </remarks>
public sealed class ToolApprovalFunctionFilter : IFunctionInvocationFilter
{
    /// <summary>
    /// The text a denied call returns to the model. It is public because the activity log uses it
    /// to mark the entry as denied instead of showing it as a successful call.
    /// </summary>
    public const string DeniedResultText = "The user denied this tool call.";

    private readonly IToolApprovalService _approvals;
    private readonly IToolApprovalPrompt _prompt;
    private readonly ILogger<ToolApprovalFunctionFilter>? _logger;

    /// <summary>Initializes a new instance of the <see cref="ToolApprovalFunctionFilter"/> class.</summary>
    /// <param name="approvals">Owns the per-session grants and the log.</param>
    /// <param name="prompt">Asks the user.</param>
    /// <param name="logger">Optional logger.</param>
    public ToolApprovalFunctionFilter(
        IToolApprovalService approvals,
        IToolApprovalPrompt prompt,
        ILogger<ToolApprovalFunctionFilter>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(approvals);
        ArgumentNullException.ThrowIfNull(prompt);

        _approvals = approvals;
        _prompt = prompt;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task OnFunctionInvocationAsync(
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var approvalContext = ToolApprovalScope.Current;

        if (approvalContext is null)
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        var functionName = GetFunctionName(context);
        var arguments = GetArguments(context);
        var granted = _approvals.IsGrantedForSession(approvalContext.SessionId, functionName);
        var grantedGlobally = _approvals.IsGrantedGlobally(functionName);
        var readOnly = ToolSafety.IsReadOnly(functionName);

        if (!ToolApprovalPolicy.NeedsApproval(
            approvalContext.Mode,
            granted,
            grantedGlobally,
            readOnly))
        {
            _approvals.Record(
                approvalContext.SessionId,
                functionName,
                arguments,
                grantedGlobally ? ToolApprovalChoice.AllowAlways : ToolApprovalChoice.AllowOnce,
                wasAsked: false);

            await next(context).ConfigureAwait(false);
            return;
        }

        var request = new ToolApprovalRequest(approvalContext.SessionId, functionName, arguments);
        var choice = await _prompt
            .AskAsync(request, context.CancellationToken)
            .ConfigureAwait(false);

        _approvals.Record(approvalContext.SessionId, functionName, arguments, choice, wasAsked: true);

        if (choice == ToolApprovalChoice.AllowForSession)
        {
            _approvals.GrantForSession(approvalContext.SessionId, functionName);
        }

        if (choice == ToolApprovalChoice.AllowAlways)
        {
            // A permanent grant covers every session and every level, so the per-session list is
            // not needed - the global check runs before the mode is even looked at.
            _approvals.GrantGlobally(functionName);
            _logger?.LogInformation(
                "Tool call '{Function}' is allowed permanently by the user.",
                functionName);
        }

        if (choice == ToolApprovalChoice.Deny)
        {
            _logger?.LogInformation(
                "Tool call '{Function}' was denied by the user for session '{Session}'.",
                functionName,
                approvalContext.SessionId);

            // Not next(): the call must not run. The result travels back to the model so it can
            // answer instead of failing the request.
            context.Result = new FunctionResult(context.Function, DeniedResultText);
            return;
        }

        await next(context).ConfigureAwait(false);
    }

    private static string GetFunctionName(FunctionInvocationContext context)
    {
        var metadata = context.Function.Metadata;

        return string.IsNullOrWhiteSpace(metadata.PluginName)
            ? metadata.Name
            : $"{metadata.PluginName}.{metadata.Name}";
    }

    private static string GetArguments(FunctionInvocationContext context)
    {
        if (context.Arguments is not { Count: > 0 } arguments)
        {
            return string.Empty;
        }

        var values = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var (key, value) in arguments)
        {
            values[key] = value;
        }

        try
        {
            return JsonSerializer.Serialize(values);
        }
        catch (NotSupportedException)
        {
            // A value the serializer cannot express must not cost the user their answer.
            return arguments.ToString() ?? string.Empty;
        }
    }
}
