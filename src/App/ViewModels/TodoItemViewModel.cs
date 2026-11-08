using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One row of the task list above the chat input. The row is a snapshot: the list is rewritten as
/// a whole by the <c>todo_write</c> tool, so a row never changes its text, only the list does.
/// </summary>
public sealed class TodoItemViewModel : ObservableObject
{
    /// <summary>Initializes a new instance of the <see cref="TodoItemViewModel"/> class.</summary>
    /// <param name="item">The entry of the conversation.</param>
    /// <param name="localization">Source of the status labels.</param>
    public TodoItemViewModel(TodoItem item, ILocalizationService localization)
    {
        Text = item.Text;
        Status = item.Status;
        StatusLabel = localization[item.Status switch
        {
            TodoStatus.Completed => "Tasks.Status.Completed",
            TodoStatus.InProgress => "Tasks.Status.InProgress",
            _ => "Tasks.Status.Pending",
        }];
    }

    /// <summary>Gets the text of the entry.</summary>
    public string Text { get; }

    /// <summary>Gets the state of the entry.</summary>
    public TodoStatus Status { get; }

    /// <summary>Gets the localized name of the state; used as tooltip.</summary>
    public string StatusLabel { get; }

    /// <summary>Gets a value indicating whether the entry is done.</summary>
    public bool IsCompleted => Status == TodoStatus.Completed;

    /// <summary>Gets a value indicating whether the entry is the one being worked on.</summary>
    public bool IsInProgress => Status == TodoStatus.InProgress;

    /// <summary>Gets the marker shown in front of the text.</summary>
    public string Glyph => Status switch
    {
        TodoStatus.Completed => "✓",
        TodoStatus.InProgress => "●",
        _ => "○",
    };
}
