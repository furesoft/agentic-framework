using System;
using System.Collections.Generic;
using System.Text;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// Splits text into overlapping chunks. Paragraph boundaries are preferred, long paragraphs are
/// broken between words, and the tail of every chunk is repeated at the start of the next one so a
/// sentence cut in half is still retrievable.
/// </summary>
public static class TextChunker
{
    /// <summary>Default maximum number of characters per chunk.</summary>
    public const int DefaultMaxCharacters = 1200;

    /// <summary>Default number of characters a chunk repeats from its predecessor.</summary>
    public const int DefaultOverlapCharacters = 200;

    /// <summary>Splits a document into chunks.</summary>
    /// <param name="text">Text to split; <see langword="null"/> yields no chunks.</param>
    /// <param name="maxCharacters">Upper bound of a single chunk.</param>
    /// <param name="overlapCharacters">
    /// Characters repeated at the start of the next chunk; clamped below <paramref name="maxCharacters"/>.
    /// </param>
    /// <returns>The chunks in reading order.</returns>
    public static IReadOnlyList<string> Chunk(
        string? text,
        int maxCharacters = DefaultMaxCharacters,
        int overlapCharacters = DefaultOverlapCharacters)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var limit = Math.Max(80, maxCharacters);
        var overlap = Math.Clamp(overlapCharacters, 0, limit / 2);
        var normalized = Normalize(text);

        var chunks = new List<string>();
        var builder = new StringBuilder(Math.Min(limit, normalized.Length));

        foreach (var segment in SplitSegments(normalized, limit))
        {
            if (builder.Length > 0 && builder.Length + 1 + segment.Length > limit)
            {
                chunks.Add(builder.ToString().Trim());
                builder.Clear();

                if (overlap > 0)
                {
                    builder.Append(Tail(chunks[^1], overlap));
                }
            }

            if (builder.Length > 0)
            {
                builder.Append('\n');
            }

            builder.Append(segment);
        }

        if (builder.Length > 0)
        {
            var last = builder.ToString().Trim();
            if (last.Length > 0)
            {
                chunks.Add(last);
            }
        }

        return chunks;
    }

    /// <summary>
    /// Normalizes line endings and collapsing whitespace runs that would otherwise eat the budget.
    /// </summary>
    /// <param name="text">Raw text.</param>
    /// <returns>Text with Unix line endings and single blank lines.</returns>
    private static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);

        var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');

        var newlineRun = 0;
        foreach (var character in normalized)
        {
            if (character == '\n')
            {
                newlineRun++;
                if (newlineRun > 2)
                {
                    continue;
                }
            }
            else
            {
                newlineRun = 0;
            }

            builder.Append(character);
        }

        return builder.ToString().Trim();
    }

    /// <summary>
    /// Splits text into atomic segments: paragraphs first, then word-wrapped pieces for paragraphs
    /// that exceed the limit on their own.
    /// </summary>
    /// <param name="text">Normalized text.</param>
    /// <param name="limit">Chunk limit.</param>
    /// <returns>Segments that are each shorter than the limit.</returns>
    private static IEnumerable<string> SplitSegments(string text, int limit)
    {
        foreach (var paragraph in text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var trimmed = paragraph.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (trimmed.Length <= limit)
            {
                yield return trimmed;
                continue;
            }

            foreach (var piece in SplitWords(trimmed, limit))
            {
                yield return piece;
            }
        }
    }

    /// <summary>Breaks an oversized paragraph between words.</summary>
    /// <param name="paragraph">Paragraph longer than the limit.</param>
    /// <param name="limit">Maximum characters per piece.</param>
    /// <returns>Pieces that fit the limit.</returns>
    private static IEnumerable<string> SplitWords(string paragraph, int limit)
    {
        var builder = new StringBuilder(limit);

        foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (builder.Length > 0 && builder.Length + 1 + word.Length > limit)
            {
                yield return builder.ToString();
                builder.Clear();
            }

            // A single word longer than the limit is cut hard, otherwise it would never fit.
            if (word.Length > limit)
            {
                for (var offset = 0; offset < word.Length; offset += limit)
                {
                    yield return word.Substring(offset, Math.Min(limit, word.Length - offset));
                }

                continue;
            }

            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            builder.Append(word);
        }

        if (builder.Length > 0)
        {
            yield return builder.ToString();
        }
    }

    /// <summary>Takes the last characters of a chunk without cutting a word.</summary>
    /// <param name="chunk">Chunk that was just finished.</param>
    /// <param name="overlap">Maximum number of characters to repeat.</param>
    /// <returns>The overlap text.</returns>
    private static string Tail(string chunk, int overlap)
    {
        if (chunk.Length <= overlap)
        {
            return chunk;
        }

        var start = chunk.Length - overlap;
        var space = chunk.IndexOf(' ', start);
        if (space < 0 || space == chunk.Length - 1)
        {
            return chunk[start..];
        }

        return chunk[(space + 1)..];
    }
}