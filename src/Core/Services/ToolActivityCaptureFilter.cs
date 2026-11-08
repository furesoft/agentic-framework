using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Reports every kernel function invocation to <see cref="ToolActivityScope"/>.
/// </summary>
/// <remarks>
/// The filter never changes a result; it only taps the call so the chat can show what the agent
/// did. It is registered before the approval filter, which means a call is reported as started
/// even while the user still has to allow it, and a denied call comes back as
/// <see cref="Models.ToolActivityState.Denied"/> instead of vanishing silently.
/// </remarks>
public sealed class ToolActivityCaptureFilter : IFunctionInvocationFilter
{
    /// <inheritdoc />
    public async Task OnFunctionInvocationAsync(
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (ToolActivityScope.Current is not { } sink)
        {
            // No host is listening: run the call without any bookkeeping.
            await next(context).ConfigureAwait(false);
            return;
        }

        var functionName = ResolveFunctionName(context);
        var arguments = ToolActivityFormatter.FormatArguments(context.Arguments);

        sink(new Models.ToolActivity(functionName, arguments, Models.ToolActivityState.Started));

        var stopwatch = Stopwatch.StartNew();

        try
        {
            await next(context).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            stopwatch.Stop();
            sink(new Models.ToolActivity(
                functionName,
                arguments,
                Models.ToolActivityState.Failed,
                ToolActivityFormatter.Shorten(exception.Message),
                stopwatch.Elapsed));

            throw;
        }

        stopwatch.Stop();

        var result = ToolActivityFormatter.FormatResult(context.Result?.GetValue<object>());

        var state = string.Equals(result, ToolApprovalFunctionFilter.DeniedResultText, StringComparison.Ordinal)
            ? Models.ToolActivityState.Denied
            : Models.ToolActivityState.Succeeded;

        sink(new Models.ToolActivity(functionName, arguments, state, result, stopwatch.Elapsed));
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
