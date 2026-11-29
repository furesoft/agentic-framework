using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Embedding service used when no provider is configured. It reports itself as unavailable so the
/// knowledge index can explain why it cannot work instead of throwing on every query.
/// </summary>
public sealed class NullEmbeddingService : IEmbeddingService
{
    /// <summary>The single stateless instance.</summary>
    public static NullEmbeddingService Instance { get; } = new();

    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public string? ModelId => null;

    /// <inheritdoc />
    public Task<IReadOnlyList<float[]>> CreateEmbeddingsAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<float[]>>([]);
}