using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Rag;
using Microsoft.Extensions.Logging;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// In-process knowledge index: chunking, embedding and cosine ranking without a vector database.
/// </summary>
/// <remarks>
/// The whole index lives in one JSON file. That is deliberately simple: a workspace knowledge base
/// holds thousands of chunks, where a linear scan is faster than any round trip, and it keeps the
/// feature free of preview packages and native extensions. Files that did not change are skipped by
/// size and write time, so re-indexing a folder only embeds what is new.
/// </remarks>
public sealed class RagService : IRagService
{
    /// <summary>Largest number of files a single folder run reads.</summary>
    public const int MaxFilesPerRun = 500;

    /// <summary>Largest number of chunks the index keeps; older documents are dropped first.</summary>
    public const int MaxChunks = 20_000;

    /// <summary>Default number of passages a search returns.</summary>
    public const int DefaultMaxResults = 5;

    /// <summary>Largest number of passages a single search may return.</summary>
    public const int MaxResultsLimit = 20;

    /// <summary>Passages below this cosine similarity are treated as "no match".</summary>
    public const float MinimumScore = 0.15f;

    private static readonly HashSet<string> SkippedDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", "node_modules", ".git", ".vs", ".idea", "artifacts", "packages", "testresults",
    };

    private readonly IEmbeddingService _embeddings;
    private readonly RagIndexStore _store;
    private readonly ILogger<RagService>? _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Creates the service.</summary>
    /// <param name="embeddings">Embedding source; the null implementation disables indexing.</param>
    /// <param name="store">Persistence of the index.</param>
    /// <param name="logger">Optional logger.</param>
    public RagService(
        IEmbeddingService embeddings,
        RagIndexStore store,
        ILogger<RagService>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(embeddings);
        ArgumentNullException.ThrowIfNull(store);

        _embeddings = embeddings;
        _store = store;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsAvailable => _embeddings.IsAvailable;

    /// <inheritdoc />
    public string IndexPath => _store.StorePath;

    /// <inheritdoc />
    public IReadOnlyList<RagDocumentInfo> GetDocuments()
    {
        var index = _store.Load();

        return [.. index.Documents
            .OrderBy(static document => document.Source, StringComparer.OrdinalIgnoreCase)
            .Select(static document => new RagDocumentInfo(
                document.Source,
                document.Chunks.Count,
                document.CharacterCount,
                document.IndexedAtUtc))];
    }

    /// <inheritdoc />
    public async Task<RagIndexResult> IndexFolderAsync(
        string folderPath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);

        var folder = Path.GetFullPath(folderPath);
        if (!Directory.Exists(folder))
        {
            throw new DirectoryNotFoundException(folder);
        }

        EnsureAvailable();

        var files = new List<string>();
        foreach (var path in EnumerateFiles(folder))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (files.Count >= MaxFilesPerRun)
            {
                break;
            }

            files.Add(path);
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var index = _store.Load();
            var scanned = 0;
            var indexed = 0;
            var unchanged = 0;
            var skipped = 0;
            var chunks = 0;

            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                scanned++;

                var outcome = await IndexCoreAsync(index, file, cancellationToken).ConfigureAwait(false);

                switch (outcome.Kind)
                {
                    case IndexOutcomeKind.Indexed:
                        indexed++;
                        chunks += outcome.Chunks;
                        break;
                    case IndexOutcomeKind.Unchanged:
                        unchanged++;
                        break;
                    default:
                        skipped++;
                        break;
                }
            }

            TrimToChunkLimit(index);
            _store.Save(index);

            _logger?.LogInformation(
                "Indexed {Folder}: {Indexed} indexed, {Unchanged} unchanged, {Skipped} skipped, {Chunks} chunks.",
                folder,
                indexed,
                unchanged,
                skipped,
                chunks);

            return new RagIndexResult(scanned, indexed, unchanged, skipped, chunks);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<RagIndexResult> IndexFileAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var path = Path.GetFullPath(filePath);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The file to index does not exist.", path);
        }

        EnsureAvailable();

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var index = _store.Load();
            var outcome = await IndexCoreAsync(index, path, cancellationToken).ConfigureAwait(false);

            if (outcome.Kind != IndexOutcomeKind.Skipped || outcome.Chunks > 0)
            {
                TrimToChunkLimit(index);
                _store.Save(index);
            }

            return new RagIndexResult(
                1,
                outcome.Kind == IndexOutcomeKind.Indexed ? 1 : 0,
                outcome.Kind == IndexOutcomeKind.Unchanged ? 1 : 0,
                outcome.Kind == IndexOutcomeKind.Skipped ? 1 : 0,
                outcome.Chunks);
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public bool RemoveDocument(string sourcePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        var path = Path.GetFullPath(sourcePath);

        lock (this)
        {
            var index = _store.Load();
            var removed = index.Documents.RemoveAll(document =>
                string.Equals(document.Source, path, StringComparison.OrdinalIgnoreCase));

            if (removed == 0)
            {
                return false;
            }

            _store.Save(index);
            return true;
        }
    }

    /// <inheritdoc />
    public void Clear()
    {
        lock (this)
        {
            _store.Save(new RagIndex());
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RagSearchHit>> SearchAsync(
        string query,
        int maxResults = DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        if (!IsAvailable)
        {
            return [];
        }

        var index = _store.Load();
        if (index.Documents.Count == 0)
        {
            return [];
        }

        var limit = Math.Clamp(maxResults, 1, MaxResultsLimit);
        var embeddings = await _embeddings
            .CreateEmbeddingsAsync([query], cancellationToken)
            .ConfigureAwait(false);

        if (embeddings.Count == 0)
        {
            return [];
        }

        var queryVector = embeddings[0];

        var hits = new List<RagSearchHit>();
        foreach (var document in index.Documents)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var chunk in document.Chunks)
            {
                var score = VectorMath.CosineSimilarity(queryVector, chunk.ReadVector());
                if (score < MinimumScore)
                {
                    continue;
                }

                hits.Add(new RagSearchHit(document.Source, chunk.Index, chunk.Text, score));
            }
        }

        return [.. hits
            .OrderByDescending(static hit => hit.Score)
            .Take(limit)];
    }

    /// <summary>Reads and embeds one file, replacing its previous entry.</summary>
    /// <param name="index">Index to modify.</param>
    /// <param name="path">File to index.</param>
    /// <param name="cancellationToken">Token to cancel the run.</param>
    /// <returns>What happened to the file.</returns>
    private async Task<IndexOutcome> IndexCoreAsync(
        RagIndex index,
        string path,
        CancellationToken cancellationToken)
    {
        FileInfo info;

        try
        {
            info = new FileInfo(path);
            if (!info.Exists || info.Length > TextFileReader.MaxFileBytes || !TextFileReader.IsSupported(path))
            {
                return new IndexOutcome(IndexOutcomeKind.Skipped, 0);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new IndexOutcome(IndexOutcomeKind.Skipped, 0);
        }

        var existing = index.Documents.FirstOrDefault(document =>
            string.Equals(document.Source, path, StringComparison.OrdinalIgnoreCase));

        if (existing is not null
            && existing.Chunks.Count > 0
            && existing.Length == info.Length
            && existing.LastWriteUtc == info.LastWriteTimeUtc)
        {
            return new IndexOutcome(IndexOutcomeKind.Unchanged, 0);
        }

        if (!TextFileReader.TryRead(path, out var text))
        {
            return new IndexOutcome(IndexOutcomeKind.Skipped, 0);
        }

        var pieces = TextChunker.Chunk(text);
        if (pieces.Count == 0)
        {
            return new IndexOutcome(IndexOutcomeKind.Skipped, 0);
        }

        var vectors = await _embeddings
            .CreateEmbeddingsAsync([.. pieces], cancellationToken)
            .ConfigureAwait(false);

        if (vectors.Count != pieces.Count)
        {
            _logger?.LogWarning(
                "Embedding service returned {Vectors} vectors for {Chunks} chunks of {Path}.",
                vectors.Count,
                pieces.Count,
                path);
            return new IndexOutcome(IndexOutcomeKind.Skipped, 0);
        }

        var chunks = new List<RagChunk>(pieces.Count);
        for (var position = 0; position < pieces.Count; position++)
        {
            var chunk = new RagChunk
            {
                Id = $"{path}#{position}",
                Source = path,
                Index = position,
                Text = pieces[position],
            };

            chunk.WriteVector(vectors[position]);
            chunks.Add(chunk);
        }

        var document = new RagDocument
        {
            Source = path,
            Length = info.Length,
            LastWriteUtc = info.LastWriteTimeUtc,
            IndexedAtUtc = DateTimeOffset.UtcNow,
            Chunks = chunks,
        };

        if (existing is not null)
        {
            index.Documents.Remove(existing);
        }

        index.Documents.Add(document);

        return new IndexOutcome(IndexOutcomeKind.Indexed, chunks.Count);
    }

    /// <summary>Enumerates supported files, skipping build output and inaccessible folders.</summary>
    /// <param name="folder">Folder to scan.</param>
    /// <returns>Candidate paths in a stable order.</returns>
        private IEnumerable<string> EnumerateFiles(string folder)
    {
        var options = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.System | FileAttributes.ReparsePoint,
        };

            // The index may live inside a folder the user indexes; it must never index itself.
            var storePath = _store.StorePath;

        IEnumerable<string> candidates;

        try
        {
            candidates = Directory.EnumerateFiles(folder, "*", options);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            yield break;
        }

        foreach (var path in candidates)
        {
            if (!TextFileReader.IsSupported(path))
            {
                continue;
            }

            if (IsInSkippedDirectory(folder, path))
            {
                continue;
            }

                var fullPath = Path.GetFullPath(path);
                if (string.Equals(fullPath, storePath, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(fullPath, storePath + ".tmp", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                yield return fullPath;
        }
    }

    /// <summary>Tells whether a path lies inside a directory the indexer never enters.</summary>
    /// <param name="root">Folder the run started in.</param>
    /// <param name="path">Candidate file.</param>
    /// <returns><see langword="true"/> when any relative segment is on the skip list.</returns>
    private static bool IsInSkippedDirectory(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        var segments = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        for (var index = 0; index < segments.Length - 1; index++)
        {
            if (SkippedDirectories.Contains(segments[index]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Drops the oldest documents until the chunk budget fits again.</summary>
    /// <param name="index">Index to trim.</param>
    private void TrimToChunkLimit(RagIndex index)
    {
        var total = index.Documents.Sum(static document => document.Chunks.Count);
        if (total <= MaxChunks)
        {
            return;
        }

        foreach (var document in index.Documents
                     .OrderBy(static document => document.IndexedAtUtc)
                     .ToList())
        {
            if (total <= MaxChunks)
            {
                break;
            }

            total -= document.Chunks.Count;
            index.Documents.Remove(document);

            _logger?.LogInformation(
                "Dropped {Source} from the knowledge index to stay within {Limit} chunks.",
                document.Source,
                MaxChunks);
        }
    }

    private void EnsureAvailable()
    {
        if (!IsAvailable)
        {
            throw new InvalidOperationException("No embedding model is configured.");
        }
    }

    private enum IndexOutcomeKind
    {
        Skipped,
        Unchanged,
        Indexed,
    }

    private readonly record struct IndexOutcome(IndexOutcomeKind Kind, int Chunks);
}