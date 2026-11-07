using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Looks for model providers that run on this machine. The well-known local endpoints are checked
/// in parallel so the settings page can offer what is actually reachable.
/// </summary>
/// <remarks>
/// Discovery is a convenience, never a prerequisite: implementations never throw for an endpoint
/// that does not answer and finish within a short deadline, so a machine without a local model
/// server stays fully usable. An empty result simply means "nothing found".
/// </remarks>
public interface ILocalProviderDiscoveryService
{
    /// <summary>Gets the local endpoints a discovery run checks, in the order they are reported.</summary>
    IReadOnlyList<ModelProviderDescriptor> Candidates { get; }

    /// <summary>Checks every candidate endpoint once.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The providers that answered, in candidate order. Empty when none of them is reachable.
    /// </returns>
    Task<IReadOnlyList<LocalProviderSuggestion>> DiscoverAsync(CancellationToken cancellationToken = default);
}
