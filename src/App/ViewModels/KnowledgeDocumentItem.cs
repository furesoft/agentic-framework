using System.IO;
using AvaloniaAgentWorkspace.Core.Rag;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One row of the knowledge base section: the file name, how much of it is indexed, and the button
/// that removes it from the index. The command belongs to the item so the nested item template needs
/// no parent lookup.
/// </summary>
public sealed class KnowledgeDocumentItem : ObservableObject
{
    /// <summary>Creates a row for an indexed document.</summary>
    /// <param name="document">Indexed document to show.</param>
    /// <param name="detail">Localized summary of chunk and character counts.</param>
        /// <param name="removeLabel">Localized caption of the remove button.</param>
    /// <param name="removeCommand">Command that removes the document from the index.</param>
        public KnowledgeDocumentItem(
            RagDocumentInfo document,
            string detail,
            string removeLabel,
            IRelayCommand removeCommand)
    {
        System.ArgumentNullException.ThrowIfNull(document);
        System.ArgumentNullException.ThrowIfNull(removeCommand);

        Source = document.Source;
        Detail = detail;
            RemoveLabel = removeLabel;
        RemoveCommand = removeCommand;
    }

    /// <summary>Gets the absolute path of the indexed file.</summary>
    public string Source { get; }

    /// <summary>Gets the file name shown as the row title.</summary>
    public string Name => Path.GetFileName(Source);

    /// <summary>Gets the localized detail line.</summary>
    public string Detail { get; }

        /// <summary>Gets the localized caption of the remove button.</summary>
        public string RemoveLabel { get; }

    /// <summary>Gets the command that removes this document from the index.</summary>
    public IRelayCommand RemoveCommand { get; }
}