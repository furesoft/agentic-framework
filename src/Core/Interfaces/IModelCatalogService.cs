using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Reads the models a provider currently offers, so the settings page can suggest them instead of
/// making the user type an id from memory.
/// </summary>
/// <remarks>
/// Implementations never throw for an unreachable or misconfigured provider — a failure is
/// reported through <see cref="ModelCatalogResult.IsSuccess"/>. Retrieving the catalog is a
/// convenience, never a prerequisite: an empty answer must leave the application usable.
/// </remarks>
public interface IModelCatalogService
{
    /// <summary>Lists the models of the active profile.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The reported models, or a classified failure.</returns>
    Task<ModelCatalogResult> GetModelsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the models of a specific profile, so a provider the user is still editing can be
    /// queried without making it the active one.
    /// </summary>
    /// <param name="profile">Profile to query; <see langword="null"/> means the active profile.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The reported models, or a classified failure.</returns>
    /// <remarks>
    /// The default implementation ignores the profile, so test doubles only have to implement the
    /// single-argument overload.
    /// </remarks>
    Task<ModelCatalogResult> GetModelsAsync(
        ModelProviderProfile? profile,
        CancellationToken cancellationToken = default)
        => GetModelsAsync(cancellationToken);
}
