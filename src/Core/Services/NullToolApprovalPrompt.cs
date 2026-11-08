using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// A prompt that denies every call. Used when no host can show a dialog: silently running the
/// call would bypass the user's choice, so the safe answer is "no".
/// </summary>
public sealed class NullToolApprovalPrompt : IModalToolApprovalPrompt
{
    private readonly ILogger<NullToolApprovalPrompt>? _logger;

    /// <summary>Initializes a new instance of the <see cref="NullToolApprovalPrompt"/> class.</summary>
    /// <param name="logger">Optional logger.</param>
    public NullToolApprovalPrompt(ILogger<NullToolApprovalPrompt>? logger = null) => _logger = logger;

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public Task<ToolApprovalChoice> AskAsync(
        ToolApprovalRequest request,
        CancellationToken cancellationToken = default)
    {
        _logger?.LogWarning(
            "No tool approval prompt is registered; the call to '{Function}' was denied.",
            request.FunctionName);

        return Task.FromResult(ToolApprovalChoice.Deny);
    }
}
