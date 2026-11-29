using System;

namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// Summary of one indexed file, shown in the settings page and by the knowledge tool.
/// </summary>
/// <param name="Source">Absolute path of the file.</param>
/// <param name="ChunkCount">Number of stored chunks.</param>
/// <param name="CharacterCount">Number of indexed characters.</param>
/// <param name="IndexedAtUtc">When the file was indexed.</param>
public sealed record RagDocumentInfo(
    string Source,
    int ChunkCount,
    int CharacterCount,
    DateTimeOffset IndexedAtUtc);