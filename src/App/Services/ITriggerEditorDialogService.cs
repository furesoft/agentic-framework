using System.Threading.Tasks;
using AvaloniaAgentWorkspace.App.ViewModels;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Opens the automation editor in a modal dialog so the automation page only keeps the list.
/// </summary>
public interface ITriggerEditorDialogService
{
    /// <summary>Gets a value indicating whether a main window is available to host the dialog.</summary>
    bool IsAvailable { get; }

    /// <summary>Shows the editor for the state currently held by <paramref name="editor"/>.</summary>
    /// <param name="editor">The page view model that acts as editing buffer.</param>
    /// <returns><see langword="true"/> when the automation was saved, otherwise <see langword="false"/>.</returns>
    Task<bool> ShowAsync(TriggersViewModel editor);
}
