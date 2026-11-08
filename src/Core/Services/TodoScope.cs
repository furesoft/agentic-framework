using System;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Carries the task list of the running chat request to the <c>todo_write</c> tool.
/// </summary>
/// <remarks>
/// An <see cref="AsyncLocal{T}"/> and not a field of the plugin, for the same reason the tool
/// approval mode travels this way: the plugin is registered once on the kernel while several
/// requests (chat, trigger, Telegram) can run at the same time and must not share one list.
/// Outside a request the scope is empty and the tool answers that it has no list to write to
/// instead of silently dropping the model's plan.
/// </remarks>
public static class TodoScope
{
    private static readonly AsyncLocal<TodoList?> CurrentList = new();

    /// <summary>Gets the task list of the logical call context, or <see langword="null"/> outside a request.</summary>
    public static TodoList? Current => CurrentList.Value;

    /// <summary>
    /// Makes <paramref name="list"/> the target of every <c>todo_write</c> call started inside the
    /// returned scope. Nesting restores the previous list.
    /// </summary>
    /// <param name="list">The list of the current request, or <see langword="null"/>.</param>
    /// <returns>The scope that ends the registration.</returns>
    public static IDisposable Begin(TodoList? list)
    {
        var previous = CurrentList.Value;
        CurrentList.Value = list;

        return new Scope(previous);
    }

    private sealed class Scope(TodoList? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentList.Value = previous;
        }
    }
}
