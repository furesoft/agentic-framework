using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Checks whether the LLM endpoint the user configured (OpenRouter or a local LM Studio) answers
/// requests at all. The probe stays deliberately cheap: it asks the OpenAI-compatible
/// <c>/models</c> route, so no tokens are generated and no model has to be loaded.
/// </summary>
public interface ILlmConnectionProbe
{
    /// <summary>Runs one reachability check against the configured endpoint.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The classified result. The method never throws for an unreachable endpoint — a failure is
    /// reported through <see cref="LlmConnectionResult.IsReachable"/>.
    /// </returns>
    Task<LlmConnectionResult> ProbeAsync(CancellationToken cancellationToken = default);
}
