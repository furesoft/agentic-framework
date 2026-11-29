using System;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// Similarity helpers for the in-process index. Keeping them here makes the ranking testable
/// without a vector database or a model.
/// </summary>
public static class VectorMath
{
    /// <summary>Computes the cosine similarity of two embeddings.</summary>
    /// <param name="left">First embedding.</param>
    /// <param name="right">Second embedding.</param>
    /// <returns>A value between -1 and 1, or 0 for missing or incompatible input.</returns>
    public static float CosineSimilarity(float[] left, float[] right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Length == 0 || left.Length != right.Length)
        {
            return 0f;
        }

        double dot = 0;
        double leftNorm = 0;
        double rightNorm = 0;

        for (var index = 0; index < left.Length; index++)
        {
            dot += left[index] * right[index];
            leftNorm += left[index] * left[index];
            rightNorm += right[index] * right[index];
        }

        if (leftNorm <= 0 || rightNorm <= 0)
        {
            return 0f;
        }

        return (float)(dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm)));
    }

    /// <summary>Scales an embedding to unit length.</summary>
    /// <param name="vector">Embedding to normalize.</param>
    /// <returns>A normalized copy; the input stays unchanged.</returns>
    public static float[] Normalize(float[] vector)
    {
        ArgumentNullException.ThrowIfNull(vector);

        var norm = 0d;
        foreach (var value in vector)
        {
            norm += value * value;
        }

        if (norm <= 0)
        {
            return (float[])vector.Clone();
        }

        var factor = (float)(1d / Math.Sqrt(norm));
        var result = new float[vector.Length];

        for (var index = 0; index < vector.Length; index++)
        {
            result[index] = vector[index] * factor;
        }

        return result;
    }
}