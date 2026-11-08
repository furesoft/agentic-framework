using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Offers the decisions that are still unanswered after a restart. The question was recorded in the
/// history before the process ended, so the user can answer it later without the caller that asked.
/// </summary>
public interface IOpenDecisionService
{
    /// <summary>
    /// Walks the open decisions of the history, newest first, and shows each one again. Answers are
    /// written back into the history so the entry stops being open.
    /// </summary>
    /// <param name="cancellationToken">Cancels the remaining offers.</param>
    Task ReofferAsync(CancellationToken cancellationToken = default);
}
