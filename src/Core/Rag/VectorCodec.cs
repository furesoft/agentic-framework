using System;
using System.Buffers.Binary;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// Encodes embeddings as base64 so the JSON index stays compact instead of holding one number per
/// line. The layout is little-endian float32 without a length prefix; the decoder derives the count
/// from the buffer size.
/// </summary>
public static class VectorCodec
{
    /// <summary>Encodes an embedding.</summary>
    /// <param name="vector">Embedding to encode.</param>
    /// <returns>Base64 text, or an empty string for an empty embedding.</returns>
    public static string Encode(float[] vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        if (vector.Length == 0)
        {
            return string.Empty;
        }

        var bytes = new byte[vector.Length * sizeof(float)];
        for (var index = 0; index < vector.Length; index++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(index * sizeof(float)), vector[index]);
        }

        return Convert.ToBase64String(bytes);
    }

    /// <summary>Decodes an embedding.</summary>
    /// <param name="encoded">Base64 text produced by <see cref="Encode"/>.</param>
    /// <returns>The embedding; empty for blank input.</returns>
    public static float[] Decode(string? encoded)
    {
        if (string.IsNullOrWhiteSpace(encoded))
        {
            return [];
        }

        var bytes = Convert.FromBase64String(encoded);
        var count = bytes.Length / sizeof(float);
        var vector = new float[count];

        for (var index = 0; index < count; index++)
        {
            vector[index] = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(index * sizeof(float)));
        }

        return vector;
    }
}