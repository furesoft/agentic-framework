using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// One indexed file. The metadata lets the indexer skip files that did not change since the last
/// run, so re-indexing a folder costs nothing for untouched documents.
/// </summary>
public sealed class RagDocument
{
    /// <summary>Gets or sets the absolute path of the indexed file.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Gets or sets the file size in bytes when it was indexed.</summary>
    public long Length { get; set; }

    /// <summary>Gets or sets the last write time of the file when it was indexed.</summary>
    public DateTimeOffset LastWriteUtc { get; set; }

    /// <summary>Gets or sets when the document was indexed.</summary>
    public DateTimeOffset IndexedAtUtc { get; set; }

    /// <summary>Gets or sets the chunks of the document in reading order.</summary>
    public List<RagChunk> Chunks { get; set; } = [];

    /// <summary>Gets the number of characters across all chunks.</summary>
    public int CharacterCount
    {
        get
        {
            var total = 0;
            foreach (var chunk in Chunks)
            {
                total += chunk.Text.Length;
            }

            return total;
        }
    }
}