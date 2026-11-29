namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// One ranked passage returned by a knowledge search.
/// </summary>
/// <param name="Source">Absolute path of the file the passage came from.</param>
/// <param name="Index">Zero-based position of the chunk inside that file.</param>
/// <param name="Text">The passage text.</param>
/// <param name="Score">Cosine similarity between the query and the passage.</param>
public sealed record RagSearchHit(string Source, int Index, string Text, float Score);