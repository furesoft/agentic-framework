using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Produces embeddings for the knowledge index. The host replaces the null implementation with one
/// that talks to the active model provider, so the core index works headless and in tests.
/// </summary>
public interface IEmbeddingService
{
    /// <summary>Gets a value indicating whether embeddings can be created right now.</summary>
    bool IsAvailable { get; }

    /// <summary>Gets the identifier of the embedding model in use, when one is configured.</summary>
    string? ModelId { get; }

    /// <summary>Creates embeddings for a batch of texts.</summary>
    /// <param name="texts">Texts to embed; the order of the result matches the input.</param>
    /// <param name="cancellationToken">Token to cancel the request.</param>
    /// <returns>One embedding per input text.</returns>
    Task<IReadOnlyList<float[]>> CreateEmbeddingsAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default);
}