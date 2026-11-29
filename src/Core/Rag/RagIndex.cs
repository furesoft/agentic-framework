using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// Root of the persisted knowledge index. The version allows a later format change to be detected
/// instead of silently misreading an old file.
/// </summary>
public sealed class RagIndex
{
    /// <summary>Current format version written by this build.</summary>
    public const int CurrentVersion = 1;

    /// <summary>Gets or sets the format version of the document.</summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>Gets or sets the indexed documents.</summary>
    public List<RagDocument> Documents { get; set; } = [];
}