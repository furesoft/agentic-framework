using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Asks the user about a pending tool call.
/// </summary>
/// <remarks>
/// The dialog itself lives in the app layer; the tool call filter only knows this contract. An
/// implementation without a window must answer with <see cref="ToolApprovalChoice.Deny"/>, because
/// nothing can be shown and silently running the call would bypass the user's choice.
/// </remarks>
public interface IToolApprovalPrompt
{
    /// <summary>Shows the call and returns the user's decision.</summary>
    /// <param name="request">The call that waits for a decision.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The decision; a cancelled dialog counts as a denial.</returns>
    Task<ToolApprovalChoice> AskAsync(ToolApprovalRequest request, CancellationToken cancellationToken = default);
}
