using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Lets view models ask the user for a file path without depending on the UI framework. The core
/// implementation returns no path at all, the application layer replaces it with a real picker.
/// </summary>
public interface IFilePickerService
{
    /// <summary>
    /// Shows an open dialog and returns the selected path, or <see langword="null"/> when the user
    /// cancels or no picker is available.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="fileTypeName">The display name of the accepted file type.</param>
    /// <param name="patterns">The glob patterns of the accepted files.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<string?> PickOpenFileAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows an open dialog that allows several files and returns the selected paths. An empty list
    /// means the user cancelled or no picker is available.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="fileTypeName">The display name of the accepted file type.</param>
    /// <param name="patterns">The glob patterns of the accepted files.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<string>> PickOpenFilesAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows a save dialog and returns the selected path, or <see langword="null"/> when the user
    /// cancels or no picker is available.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="fileTypeName">The display name of the written file type.</param>
    /// <param name="patterns">The glob patterns of the written files.</param>
    /// <param name="suggestedFileName">The file name proposed in the dialog.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<string?> PickSaveFileAsync(
        string title,
        string fileTypeName,
        IReadOnlyList<string> patterns,
        string suggestedFileName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows a folder dialog and returns the selected folder, or <see langword="null"/> when the
    /// user cancels or no picker is available.
    /// </summary>
    /// <param name="title">The dialog title.</param>
    /// <param name="startPath">
    /// The folder the dialog opens in; ignored when it does not exist.
    /// </param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<string?> PickFolderAsync(
        string title,
        string? startPath = null,
        CancellationToken cancellationToken = default);
}
