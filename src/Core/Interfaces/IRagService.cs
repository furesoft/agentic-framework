using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Rag;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Local knowledge base: indexes text files, stores their embeddings and answers similarity
/// searches. Everything runs in the process, so no vector database or server is involved.
/// </summary>
public interface IRagService
{
    /// <summary>Gets a value indicating whether an embedding model is configured.</summary>
    bool IsAvailable { get; }

    /// <summary>Gets the full path of the index file.</summary>
    string IndexPath { get; }

    /// <summary>Lists the indexed documents.</summary>
    /// <returns>One entry per indexed file.</returns>
    IReadOnlyList<RagDocumentInfo> GetDocuments();

    /// <summary>Indexes every supported text file below a folder and replaces their old entries.</summary>
    /// <param name="folderPath">Folder to scan recursively.</param>
    /// <param name="cancellationToken">Token to cancel the run.</param>
    /// <returns>Counts of the run.</returns>
    Task<RagIndexResult> IndexFolderAsync(string folderPath, CancellationToken cancellationToken = default);

    /// <summary>Indexes a single file and replaces its old entry.</summary>
    /// <param name="filePath">File to index.</param>
    /// <param name="cancellationToken">Token to cancel the run.</param>
    /// <returns>Counts of the run.</returns>
    Task<RagIndexResult> IndexFileAsync(string filePath, CancellationToken cancellationToken = default);

    /// <summary>Removes a document from the index.</summary>
    /// <param name="sourcePath">Path of the indexed file.</param>
    /// <returns><see langword="true"/> when an entry was removed.</returns>
    bool RemoveDocument(string sourcePath);

    /// <summary>Removes every document from the index.</summary>
    void Clear();

    /// <summary>Searches the index for passages similar to the query.</summary>
    /// <param name="query">Question or phrase to look for.</param>
    /// <param name="maxResults">Maximum number of passages to return.</param>
    /// <param name="cancellationToken">Token to cancel the query.</param>
    /// <returns>The best matching passages, most similar first.</returns>
    Task<IReadOnlyList<RagSearchHit>> SearchAsync(
        string query,
        int maxResults = 5,
        CancellationToken cancellationToken = default);
}