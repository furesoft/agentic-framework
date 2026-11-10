using System;
using System.Diagnostics;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Reports every kernel function invocation to <see cref="ToolActivityScope"/> and - when the host
/// registers one - to the developer tool log.
/// </summary>
/// <remarks>
/// The filter never changes a result; it only taps the call so the chat can show what the agent
/// did. It is registered before the approval filter, which means a call is reported as started
/// even while the user still has to allow it, and a denied call comes back as
/// <see cref="ToolActivityState.Denied"/> instead of vanishing silently.
/// <para>
/// The two sinks are independent on purpose: the chat observer only exists while a message is being
/// answered, while the tool log should also show calls that run outside a chat - a trigger, for
/// example. The bookkeeping therefore only stops when neither of them is present.
/// </para>
/// </remarks>
public sealed class ToolActivityCaptureFilter : IFunctionInvocationFilter
{
    private readonly IToolCallLog? _log;

    /// <summary>Initializes a new instance of the <see cref="ToolActivityCaptureFilter"/> class.</summary>
    /// <param name="log">Optional developer log that keeps the raw payloads of every call.</param>
    public ToolActivityCaptureFilter(IToolCallLog? log = null)
    {
        _log = log;
    }

    /// <inheritdoc />
    public async Task OnFunctionInvocationAsync(
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var sink = ToolActivityScope.Current;

        if (sink is null && _log is null)
        {
            // No host is listening: run the call without any bookkeeping.
            await next(context).ConfigureAwait(false);
            return;
        }

        var functionName = ResolveFunctionName(context);
        var arguments = ToolActivityFormatter.FormatArguments(context.Arguments);
        var rawArguments = ToolActivityFormatter.FormatArguments(
            context.Arguments,
            ToolCallLogEntry.MaxPayloadCharacters);

        sink?.Invoke(new ToolActivity(functionName, arguments, ToolActivityState.Started));

        var callId = _log?.Start(functionName, ToolApprovalScope.Current?.SessionId, rawArguments);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            await next(context).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();

            sink?.Invoke(new ToolActivity(
                functionName,
                arguments,
                ToolActivityState.Failed,
                ToolActivityFormatter.Shorten(exception.Message),
                stopwatch.Elapsed));

            if (callId is { } failedId)
            {
                _log?.Complete(
                    failedId,
                    ToolActivityState.Failed,
                    ToolActivityFormatter.Shorten(exception.Message, ToolCallLogEntry.MaxPayloadCharacters),
                    stopwatch.Elapsed);
            }

            throw;
        }

        stopwatch.Stop();

        var value = context.Result?.GetValue<object>();
        var result = ToolActivityFormatter.FormatResult(value);
        var rawResult = ToolActivityFormatter.FormatResult(value, ToolCallLogEntry.MaxPayloadCharacters);

        var state = string.Equals(result, ToolApprovalFunctionFilter.DeniedResultText, StringComparison.Ordinal)
            ? ToolActivityState.Denied
            : ToolActivityState.Succeeded;

        sink?.Invoke(new ToolActivity(functionName, arguments, state, result, stopwatch.Elapsed));

        if (callId is { } id)
        {
            _log?.Complete(id, state, rawResult, stopwatch.Elapsed);
        }
    }

    /// <summary>Builds the name the log shows, preferring the plugin-qualified form.</summary>
    private static string ResolveFunctionName(FunctionInvocationContext context)
    {
        var metadata = context.Function.Metadata;

        return string.IsNullOrWhiteSpace(metadata.PluginName)
            ? metadata.Name
            : $"{metadata.PluginName}.{metadata.Name}";
    }
}
