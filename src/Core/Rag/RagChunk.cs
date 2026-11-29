using System;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// One indexed piece of a document together with its embedding. Vectors are stored as a compact
/// base64 blob so the index file stays readable and small.
/// </summary>
public sealed class RagChunk
{
    /// <summary>Gets or sets the stable identifier, derived from source and position.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the absolute path of the file the chunk came from.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Gets or sets the zero-based position inside the document.</summary>
    public int Index { get; set; }

    /// <summary>Gets or sets the chunk text as it was embedded.</summary>
    public string Text { get; set; } = string.Empty;

    /// <summary>Gets or sets the embedding, encoded by <see cref="VectorCodec"/>.</summary>
    public string Vector { get; set; } = string.Empty;

    /// <summary>Decodes the stored embedding.</summary>
    /// <returns>The embedding as a float array.</returns>
    public float[] ReadVector() => VectorCodec.Decode(Vector);

    /// <summary>Stores an embedding for this chunk.</summary>
    /// <param name="vector">Embedding to store.</param>
    public void WriteVector(float[] vector)
    {
        ArgumentNullException.ThrowIfNull(vector);
        Vector = VectorCodec.Encode(vector);
    }
}