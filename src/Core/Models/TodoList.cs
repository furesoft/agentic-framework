using System;
using System.Collections.Generic;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// The text and state of an entry the agent wants to write.
/// </summary>
/// <param name="Text">The text of the entry.</param>
/// <param name="Status">The state of the entry; defaults to <see cref="TodoStatus.Pending"/>.</param>
public sealed record TodoDraft(string Text, TodoStatus Status = TodoStatus.Pending);

/// <summary>
/// Outcome of a write attempt against a <see cref="TodoList"/>.
/// </summary>
/// <remarks>
/// A rejection carries a localization key instead of a sentence: the caller decides in which
/// language the model is told what went wrong, and the wording stays in the catalogs. Invalid
/// input is a normal outcome here — it comes back to the model to fix, it is not an error.
/// </remarks>
/// <param name="IsValid">Whether the list was accepted and applied.</param>
/// <param name="ErrorKey">Localization key describing the rejection.</param>
/// <param name="ErrorArgument">Optional value for the placeholder of the error text.</param>
public sealed record TodoValidationResult(bool IsValid, string? ErrorKey = null, string? ErrorArgument = null)
{
    /// <summary>Gets the result of an accepted write.</summary>
    public static TodoValidationResult Valid { get; } = new(true);

    /// <summary>Creates a rejection.</summary>
    /// <param name="key">Localization key describing the rejection.</param>
    /// <param name="argument">Optional value for the placeholder of the error text.</param>
    /// <returns>The rejection.</returns>
    public static TodoValidationResult Invalid(string key, string? argument = null) => new(false, key, argument);
}

/// <summary>
/// The task list of one conversation: what the agent plans, what it works on and what is done.
/// </summary>
/// <remarks>
/// <para>
/// The list is always written as a whole. There is no "add one entry" and no "flip one status",
/// because a model that can patch a list silently produces duplicates and reordered rows; a full
/// replacement keeps the list equal to what the model intended and lets the validation run on the
/// complete picture (exactly one entry in progress, no empty texts, a sane length).
/// </para>
/// <para>
/// The type is thread-safe: the model may write into it from a kernel call while the UI reads the
/// counters. Every mutation raises <see cref="Changed"/> outside the lock.
/// </para>
/// <para>
/// It is serialized together with the conversation. Loading a list never fails — an inconsistent
/// file is repaired instead (see <see cref="Restore"/>), so an old or hand-edited session still
/// opens.
/// </para>
/// </remarks>
public sealed class TodoList
{
    /// <summary>Maximum number of entries a list may hold.</summary>
    public const int MaxItems = 20;

    private readonly object _gate = new();
    private List<TodoItem> _items = [];

    /// <summary>Raised after every change of the list.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Gets or sets the entries of the list. The setter is the way the serializer restores a saved
    /// list; it repairs an inconsistent payload instead of failing the whole conversation.
    /// </summary>
    public List<TodoItem> Items
    {
        get
        {
            lock (_gate)
            {
                return [.. _items];
            }
        }

        set => Restore(value);
    }

    /// <summary>Gets the number of entries.</summary>
    public int TotalCount
    {
        get
        {
            lock (_gate)
            {
                return _items.Count;
            }
        }
    }

    /// <summary>Gets the number of completed entries.</summary>
    public int CompletedCount
    {
        get
        {
            lock (_gate)
            {
                return _items.Count(item => item.Status == TodoStatus.Completed);
            }
        }
    }

    /// <summary>Gets a value indicating whether the list holds no entry at all.</summary>
    public bool IsEmpty => TotalCount == 0;

    /// <summary>Gets the entry the agent is working on, or <see langword="null"/>.</summary>
    public TodoItem? InProgressItem
    {
        get
        {
            lock (_gate)
            {
                return _items.FirstOrDefault(item => item.Status == TodoStatus.InProgress);
            }
        }
    }

    /// <summary>
    /// Replaces the whole list. The order of the drafts becomes the order of the entries.
    /// </summary>
    /// <param name="drafts">The complete new list.</param>
    /// <returns>
    /// <see cref="TodoValidationResult.Valid"/> when the list was applied; otherwise a rejection
    /// naming the violated rule. The existing list is untouched in that case.
    /// </returns>
    public TodoValidationResult TrySetItems(IReadOnlyList<TodoDraft>? drafts)
    {
        var validation = Validate(drafts);

        if (validation is not null)
        {
            return validation;
        }

        var items = new List<TodoItem>(drafts!.Count);

        for (var index = 0; index < drafts.Count; index++)
        {
            items.Add(new TodoItem
            {
                Id = Guid.NewGuid().ToString("N"),
                Text = drafts[index].Text.Trim(),
                Status = drafts[index].Status,
                Order = index,
            });
        }

        lock (_gate)
        {
            _items = items;
        }

        Changed?.Invoke(this, EventArgs.Empty);

        return TodoValidationResult.Valid;
    }

    /// <summary>Empties the list.</summary>
    public void Clear()
    {
        lock (_gate)
        {
            if (_items.Count == 0)
            {
                return;
            }

            _items = [];
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Replaces the list with saved entries, repairing what a broken file may contain: empty texts
    /// are dropped, the order is renumbered, the length is capped and only the first entry stays
    /// "in progress".
    /// </summary>
    /// <param name="items">The saved entries; may be <see langword="null"/>.</param>
    public void Restore(IEnumerable<TodoItem>? items)
    {
        var repaired = new List<TodoItem>();
        var hasInProgress = false;

        foreach (var item in items ?? [])
        {
            if (item is null || string.IsNullOrWhiteSpace(item.Text) || repaired.Count >= MaxItems)
            {
                continue;
            }

            var status = item.Status;

            if (status == TodoStatus.InProgress)
            {
                if (hasInProgress)
                {
                    status = TodoStatus.Pending;
                }
                else
                {
                    hasInProgress = true;
                }
            }

            repaired.Add(new TodoItem
            {
                Id = string.IsNullOrWhiteSpace(item.Id) ? Guid.NewGuid().ToString("N") : item.Id,
                Text = item.Text.Trim(),
                Status = status,
                Order = repaired.Count,
            });
        }

        lock (_gate)
        {
            _items = repaired;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Checks the rules a complete list has to satisfy.</summary>
    /// <param name="drafts">The proposed list.</param>
    /// <returns><see langword="null"/> when the list is acceptable, else the rejection.</returns>
    private static TodoValidationResult? Validate(IReadOnlyList<TodoDraft>? drafts)
    {
        if (drafts is null || drafts.Count == 0)
        {
            return TodoValidationResult.Invalid("Tasks.Error.Empty");
        }

        if (drafts.Count > MaxItems)
        {
            return TodoValidationResult.Invalid("Tasks.Error.TooMany", MaxItems.ToString());
        }

        var inProgress = 0;

        for (var index = 0; index < drafts.Count; index++)
        {
            var draft = drafts[index];

            if (string.IsNullOrWhiteSpace(draft.Text))
            {
                return TodoValidationResult.Invalid("Tasks.Error.EmptyText", (index + 1).ToString());
            }

            if (draft.Status == TodoStatus.InProgress)
            {
                inProgress++;
            }
        }

        if (inProgress == 0)
        {
            return TodoValidationResult.Invalid("Tasks.Error.NoInProgress");
        }

        return inProgress > 1
            ? TodoValidationResult.Invalid("Tasks.Error.MultipleInProgress")
            : null;
    }
}
