namespace AvaloniaAgentWorkspace.Core.Rag;

/// <summary>
/// Outcome of an indexing run. Counts are reported instead of throwing so a folder with a few
/// unreadable files still indexes everything else.
/// </summary>
/// <param name="FilesScanned">Files that matched the supported extensions.</param>
/// <param name="FilesIndexed">Files that were (re-)embedded.</param>
/// <param name="FilesUnchanged">Files skipped because their size and write time were unchanged.</param>
/// <param name="FilesSkipped">Files skipped because they were too large or not text.</param>
/// <param name="Chunks">Chunks written by this run.</param>
public sealed record RagIndexResult(
    int FilesScanned,
    int FilesIndexed,
    int FilesUnchanged,
    int FilesSkipped,
    int Chunks)
{
    /// <summary>Gets a value indicating whether the run found nothing to do.</summary>
    public bool IsEmpty => FilesScanned == 0;
}