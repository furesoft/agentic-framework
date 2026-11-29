using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Rag;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the local knowledge base: chunking, vector helpers, persistence and the ranking that the
/// knowledge tool exposes to the model. Embeddings are faked, so nothing here needs a provider.
/// </summary>
public sealed class RagTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "rag-tests-" + Guid.NewGuid().ToString("N"));

    public RagTests() => Directory.CreateDirectory(_directory);

    [Fact]
    public void Chunk_ReturnsNothingForBlankText()
        => Assert.Empty(TextChunker.Chunk("   \n\n  "));

    [Fact]
    public void Chunk_KeepsShortTextInOnePiece()
    {
        var chunks = TextChunker.Chunk("A short note about vectors.");

        var single = Assert.Single(chunks);
        Assert.Equal("A short note about vectors.", single);
    }

    [Fact]
    public void Chunk_SplitsLongTextAndRespectsTheLimit()
    {
        var text = string.Join("\n\n", Enumerable.Range(0, 40).Select(index => $"Paragraph {index} " + new string('x', 120)));

        var chunks = TextChunker.Chunk(text, maxCharacters: 400, overlapCharacters: 50);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.True(chunk.Length <= 400, $"chunk was {chunk.Length} characters"));
    }

    [Fact]
    public void Chunk_RepeatsTheTailSoCutSentencesStayFindable()
    {
        var text = string.Join("\n\n", Enumerable.Range(0, 20).Select(index => $"Paragraph {index} " + new string('y', 100)));

        var chunks = TextChunker.Chunk(text, maxCharacters: 300, overlapCharacters: 60);

        Assert.True(chunks.Count > 1);
        var tail = chunks[0][^20..];
        Assert.Contains(tail.Split(' ')[^1], chunks[1]);
    }

    [Fact]
    public void CosineSimilarity_IsOneForIdenticalVectors()
        => Assert.Equal(1f, VectorMath.CosineSimilarity([1f, 2f, 3f], [1f, 2f, 3f]), 3);

    [Fact]
    public void CosineSimilarity_IsZeroForUnrelatedVectors()
        => Assert.Equal(0f, VectorMath.CosineSimilarity([1f, 0f], [0f, 1f]), 3);

    [Fact]
    public void CosineSimilarity_IsZeroForDifferentDimensions()
        => Assert.Equal(0f, VectorMath.CosineSimilarity([1f, 0f], [1f, 0f, 0f]));

    [Fact]
    public void VectorCodec_RoundTripsAnEmbedding()
    {
        float[] vector = [0.25f, -1.5f, 42f];

        var decoded = VectorCodec.Decode(VectorCodec.Encode(vector));

        Assert.Equal(vector, decoded);
    }

    [Fact]
    public void Store_ReturnsAnEmptyIndexForACorruptFile()
    {
        var path = Path.Combine(_directory, RagIndexStore.FileName);
        File.WriteAllText(path, "{ not json");

        var store = new RagIndexStore(() => _directory);

        Assert.Empty(store.Load().Documents);
    }

    [Fact]
    public void Store_RoundTripsTheIndex()
    {
        var store = new RagIndexStore(() => _directory);
        var index = new RagIndex();
        var document = new RagDocument { Source = Path.Combine(_directory, "a.md"), Length = 12 };
        var chunk = new RagChunk { Id = "a#0", Source = document.Source, Text = "hello" };
        chunk.WriteVector([1f, 0f]);
        document.Chunks.Add(chunk);
        index.Documents.Add(document);

        store.Save(index);

        var reloaded = new RagIndexStore(() => _directory).Load();
        var stored = Assert.Single(reloaded.Documents);
        Assert.Equal("hello", Assert.Single(stored.Chunks).Text);
        Assert.Equal([1f, 0f], stored.Chunks[0].ReadVector());
    }

    [Fact]
    public async Task IndexFolder_IndexesTextFilesAndFindsTheBestPassage()
    {
        Write("alpha.md", "alpha facts about vectors");
        Write("beta.md", "beta facts about cooking");

        var rag = CreateService();

        var result = await rag.IndexFolderAsync(_directory);

        Assert.Equal(2, result.FilesIndexed);
        Assert.Equal(2, result.Chunks);

        var hits = await rag.SearchAsync("alpha");

        var hit = Assert.Single(hits);
        Assert.EndsWith("alpha.md", hit.Source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("alpha", hit.Text);
    }

    [Fact]
    public async Task IndexFolder_SkipsUnchangedFilesOnASecondRun()
    {
            Write("alpha.md", "alpha facts about vectors");
        var rag = CreateService();

        await rag.IndexFolderAsync(_directory);
        var second = await rag.IndexFolderAsync(_directory);

            Assert.Equal(0, second.FilesIndexed);
        Assert.Equal(1, second.FilesUnchanged);
    }

    [Fact]
    public async Task IndexFolder_SkipsBinaryContent()
    {
        var path = Path.Combine(_directory, "binary.md");
        await File.WriteAllBytesAsync(path, [0x00, 0x01, 0x02, 0x00]);

        var rag = CreateService();
        var result = await rag.IndexFolderAsync(_directory);

        Assert.Equal(1, result.FilesSkipped);
        Assert.Empty(rag.GetDocuments());
    }

    [Fact]
    public async Task RemoveDocument_DropsTheEntry()
    {
        var path = Write("alpha.md", "alpha facts");
        var rag = CreateService();
        await rag.IndexFolderAsync(_directory);

        Assert.True(rag.RemoveDocument(path));
        Assert.Empty(rag.GetDocuments());
        Assert.False(rag.RemoveDocument(path));
    }

    [Fact]
    public async Task Search_WithoutEmbeddingModelReturnsNothing()
    {
        Write("alpha.md", "alpha facts");
        var rag = new RagService(
            NullEmbeddingService.Instance,
            new RagIndexStore(() => _directory));

        Assert.False(rag.IsAvailable);
        Assert.Empty(await rag.SearchAsync("alpha"));
    }

    [Fact]
    public async Task KnowledgeTool_ReturnsSourceAndPassage()
    {
        Write("alpha.md", "alpha facts about vectors");
            var rag = CreateService();
            var plugin = new KnowledgePlugin(rag);
        await rag.IndexFolderAsync(_directory);

        var answer = await plugin.SearchKnowledgeAsync("alpha");

        Assert.Contains("alpha.md", answer);
        Assert.Contains("alpha facts", answer);
    }

    [Fact]
        public async Task KnowledgeTool_ExplainsAMissingEmbeddingModel()
    {
        var plugin = new KnowledgePlugin(new RagService(
            NullEmbeddingService.Instance,
            new RagIndexStore(() => _directory)));

            var answer = await plugin.SearchKnowledgeAsync("anything");

            Assert.Contains("embedding model", answer, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
            // A locked temp folder must not fail the test run.
        }
    }

    private RagService CreateService() => new(
        new KeywordEmbeddingService(),
        new RagIndexStore(() => _directory));

    private string Write(string name, string content)
    {
        var path = Path.Combine(_directory, name);
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>
    /// Deterministic stand-in for a provider: every known keyword gets its own axis, so a search
    /// for that keyword can only match the document that contains it.
    /// </summary>
    private sealed class KeywordEmbeddingService : IEmbeddingService
    {
        private static readonly string[] Keywords = ["alpha", "beta", "gamma", "delta"];

        public bool IsAvailable => true;

        public string? ModelId => "test-embedding";

        public Task<IReadOnlyList<float[]>> CreateEmbeddingsAsync(
            IReadOnlyList<string> texts,
            CancellationToken cancellationToken = default)
        {
            var vectors = new List<float[]>(texts.Count);

            foreach (var text in texts)
            {
                var vector = new float[Keywords.Length];
                for (var index = 0; index < Keywords.Length; index++)
                {
                    vector[index] = text.Contains(Keywords[index], StringComparison.OrdinalIgnoreCase) ? 1f : 0f;
                }

                if (vector.All(value => value == 0f))
                {
                    vector[0] = 0.0001f;
                }

                vectors.Add(VectorMath.Normalize(vector));
            }

            return Task.FromResult<IReadOnlyList<float[]>>(vectors);
        }
    }
}