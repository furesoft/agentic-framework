using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Supplies capabilities, token limits and reference prices for a model from a locally cached
/// snapshot of the public <c>models.dev</c> database, so the application does not have to guess a
/// model's abilities from its name alone.
/// </summary>
/// <remarks>
/// The snapshot is a convenience, never a prerequisite: an implementation must answer with
/// <see langword="null"/> for anything it does not know and must never throw because the source
/// is unreachable.
/// </remarks>
public interface IModelMetadataSource
{
    /// <summary>
    /// Loads the cached snapshot and downloads a fresh one when the copy on disk is older than the
    /// configured maximum age. Calling this more than once a day costs no request.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// <see langword="true"/> when a snapshot is available afterwards (freshly downloaded or read
    /// from disk), <see langword="false"/> when nothing could be obtained.
    /// </returns>
    Task<bool> RefreshAsync(CancellationToken cancellationToken = default);

    /// <summary>Looks up what is known about a model without any I/O.</summary>
    /// <param name="modelId">Model id as the provider reports it.</param>
    /// <returns>The description, or <see langword="null"/> when the snapshot does not know it.</returns>
    ModelMetadata? Find(string? modelId);
}
