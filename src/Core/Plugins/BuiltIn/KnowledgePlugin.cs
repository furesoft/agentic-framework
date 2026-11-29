using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Rag;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Gives an agent access to the local knowledge base: search indexed passages, list sources, and add
/// or drop folders. The index itself is <see cref="IRagService"/>; this plugin only formats results
/// for the model, so the same numbers reach the settings page and the conversation.
/// </summary>
public sealed class KnowledgePlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Knowledge";

    /// <summary>Maximum characters of a single passage handed to the model.</summary>
    public const int MaxSnippetCharacters = 1_200;

    private readonly IRagService? _rag;
    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="KnowledgePlugin"/> class.</summary>
    /// <param name="rag">Knowledge base; <see langword="null"/> answers with a localized hint.</param>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public KnowledgePlugin(IRagService? rag, ILocalizationService? localization = null)
    {
        _rag = rag;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.FileSystem;

    /// <summary>Searches the local knowledge base.</summary>
    /// <param name="query">What to look for.</param>
    /// <param name="maxResults">Maximum number of passages.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The best matching passages with their sources.</returns>
    [KernelFunction("search_knowledge")]
    [Description("Searches the user's local knowledge base (indexed documents and notes) and returns the best matching passages with their file paths. Use it before answering questions about the user's own documents instead of guessing.")]
    public async Task<string> SearchKnowledgeAsync(
        [Description("Question or keywords to search for.")] string query,
        [Description("Maximum number of passages, 1-20.")] int maxResults = RagService.DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        if (_rag is null)
        {
            return Text("Unavailable", "The knowledge base is not available.");
        }

        if (!_rag.IsAvailable)
        {
            return Text("NoModel", "No embedding model is configured, so the knowledge base cannot be searched.");
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return Text("EmptyQuery", "Pass a question or keywords to search for.");
        }

        var hits = await _rag
            .SearchAsync(query.Trim(), maxResults, cancellationToken)
            .ConfigureAwait(false);

        if (hits.Count == 0)
        {
            return _localization?.Get("Plugin.BuiltIn.Knowledge.NoResults", query.Trim())
                ?? $"No matching passage was found for '{query.Trim()}'.";
        }

        var builder = new StringBuilder();
        foreach (var hit in hits)
        {
            if (builder.Length > 0)
            {
                builder.AppendLine();
            }

            var snippet = hit.Text.Length <= MaxSnippetCharacters
                ? hit.Text
                : hit.Text[..MaxSnippetCharacters] + " …";

            builder.Append('[')
                .Append(hit.Source)
                .Append(" #")
                .Append(hit.Index.ToString(CultureInfo.InvariantCulture))
                .Append("] ")
                .AppendLine(snippet);
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Lists the indexed documents.</summary>
    /// <returns>One line per indexed file.</returns>
    [KernelFunction("list_knowledge_sources")]
    [Description("Lists the documents that are currently indexed in the local knowledge base, with their chunk counts.")]
    public string ListKnowledgeSources()
    {
        if (_rag is null)
        {
            return Text("Unavailable", "The knowledge base is not available.");
        }

        var documents = _rag.GetDocuments();
        if (documents.Count == 0)
        {
            return Text("NoSources", "No documents are indexed yet.");
        }

        return string.Join(
            Environment.NewLine,
            documents.Select(document => string.Create(
                CultureInfo.InvariantCulture,
                $"{document.Source} ({document.ChunkCount} chunks, {document.CharacterCount} characters)")));
    }

    /// <summary>Indexes every supported text file below a folder.</summary>
    /// <param name="folder">Folder to index.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A localized summary of the run.</returns>
    [KernelFunction("index_knowledge_folder")]
    [Description("Indexes every text file below a folder into the local knowledge base. Use it when the user asks to make a folder searchable.")]
    public async Task<string> IndexKnowledgeFolderAsync(
        [Description("Absolute path of the folder to index.")] string folder,
        CancellationToken cancellationToken = default)
    {
        if (_rag is null)
        {
            return Text("Unavailable", "The knowledge base is not available.");
        }

        if (!_rag.IsAvailable)
        {
            return Text("NoModel", "No embedding model is configured, so documents cannot be indexed.");
        }

        if (string.IsNullOrWhiteSpace(folder))
        {
            return Text("EmptyFolder", "Pass the absolute path of a folder to index.");
        }

        try
        {
            var result = await _rag
                .IndexFolderAsync(folder.Trim(), cancellationToken)
                .ConfigureAwait(false);

            return _localization?.Get(
                    "Plugin.BuiltIn.Knowledge.Indexed",
                    result.FilesIndexed,
                    result.FilesUnchanged,
                    result.FilesSkipped,
                    result.Chunks)
                ?? $"Indexed {result.FilesIndexed} file(s), {result.FilesUnchanged} unchanged, {result.FilesSkipped} skipped, {result.Chunks} chunk(s).";
        }
        catch (DirectoryNotFoundException)
        {
            return _localization?.Get("Plugin.BuiltIn.Knowledge.FolderMissing", folder.Trim())
                ?? $"The folder '{folder.Trim()}' does not exist.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return _localization?.Get("Plugin.BuiltIn.Knowledge.FolderFailed", ex.Message)
                ?? $"The folder could not be indexed: {ex.Message}";
        }
    }

    /// <summary>Removes one document from the index.</summary>
    /// <param name="source">Path of the indexed file.</param>
    /// <returns>A localized confirmation.</returns>
    [KernelFunction("remove_knowledge_source")]
    [Description("Removes one document from the local knowledge base. The file itself is not deleted.")]
    public string RemoveKnowledgeSource(
        [Description("Absolute path of the indexed file.")] string source)
    {
        if (_rag is null)
        {
            return Text("Unavailable", "The knowledge base is not available.");
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            return Text("EmptyFolder", "Pass the path of the indexed file to remove.");
        }

        return _rag.RemoveDocument(source.Trim())
            ? _localization?.Get("Plugin.BuiltIn.Knowledge.Removed", source.Trim())
              ?? $"'{source.Trim()}' was removed from the knowledge base."
            : _localization?.Get("Plugin.BuiltIn.Knowledge.NotIndexed", source.Trim())
              ?? $"'{source.Trim()}' is not part of the knowledge base.";
    }

    private string Text(string suffix, string fallback)
        => _localization?[$"Plugin.BuiltIn.Knowledge.{suffix}"] ?? fallback;
}