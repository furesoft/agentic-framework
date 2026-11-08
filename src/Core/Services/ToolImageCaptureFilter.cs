using System;
using System.Threading.Tasks;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Copies the images of every kernel function result into <see cref="ToolImageScope"/>.
/// </summary>
/// <remarks>
/// A tool such as <c>Window.screenshot</c> answers with an <c>ImageContent</c> that only the model
/// gets to see. The filter does not change the result; it taps it so the host can show the image.
/// </remarks>
public sealed class ToolImageCaptureFilter : IFunctionInvocationFilter
{
    /// <inheritdoc />
    public async Task OnFunctionInvocationAsync(
        FunctionInvocationContext context,
        Func<FunctionInvocationContext, Task> next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        await next(context).ConfigureAwait(false);

        if (context.Result is { } result)
        {
            ToolImageScope.Capture(result.GetValue<object>());
        }
    }
}
