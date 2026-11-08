using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the task list of a conversation: full replacement, the validation rules, the counters
/// and the roundtrip through the session file.
/// </summary>
public sealed class TodoListTests
{
    [Fact]
    public void TrySetItems_ReplacesWholeList_InGivenOrder()
    {
        var list = new TodoList();
        list.TrySetItems([new TodoDraft("Erstens"), new TodoDraft("Zweitens", TodoStatus.InProgress)]);

        var result = list.TrySetItems(
        [
            new TodoDraft("A", TodoStatus.Completed),
            new TodoDraft("B", TodoStatus.InProgress),
        ]);

        Assert.True(result.IsValid);
        Assert.Equal(2, list.TotalCount);
        Assert.Equal(["A", "B"], list.Items.Select(item => item.Text));
        Assert.Equal([0, 1], list.Items.Select(item => item.Order));
        Assert.Equal("B", list.InProgressItem?.Text);
        Assert.Equal(1, list.CompletedCount);
    }

    [Fact]
    public void TrySetItems_TrimsTexts()
    {
        var list = new TodoList();
        list.TrySetItems([new TodoDraft("  Aufgabe  ", TodoStatus.InProgress)]);

        Assert.Equal("Aufgabe", list.Items[0].Text);
    }

    [Fact]
    public void TrySetItems_RaisesChangedOncePerAcceptedWrite()
    {
        var list = new TodoList();
        var raised = 0;
        list.Changed += (_, _) => raised++;

        list.TrySetItems([new TodoDraft("A", TodoStatus.InProgress)]);
        list.TrySetItems([]);

        Assert.Equal(1, raised);
    }

    [Fact]
    public void TrySetItems_RejectsMissingList()
    {
        var list = new TodoList();
        var result = list.TrySetItems(null);

        Assert.False(result.IsValid);
        Assert.Equal("Tasks.Error.Empty", result.ErrorKey);
        Assert.Equal(0, list.TotalCount);
    }

    [Fact]
    public void TrySetItems_RejectsMoreThanTwentyItems()
    {
        var list = new TodoList();
        var drafts = Enumerable.Range(1, TodoList.MaxItems + 1)
            .Select(index => new TodoDraft($"Aufgabe {index}", index == 1 ? TodoStatus.InProgress : TodoStatus.Pending))
            .ToList();

        var result = list.TrySetItems(drafts);

        Assert.False(result.IsValid);
        Assert.Equal("Tasks.Error.TooMany", result.ErrorKey);
        Assert.Equal(TodoList.MaxItems.ToString(), result.ErrorArgument);
        Assert.Equal(0, list.TotalCount);
    }

    [Fact]
    public void TrySetItems_RejectsEmptyText_NamingThePosition()
    {
        var list = new TodoList();

        var result = list.TrySetItems(
        [
            new TodoDraft("A", TodoStatus.InProgress),
            new TodoDraft("   "),
        ]);

        Assert.False(result.IsValid);
        Assert.Equal("Tasks.Error.EmptyText", result.ErrorKey);
        Assert.Equal("2", result.ErrorArgument);
    }

    [Fact]
    public void TrySetItems_RejectsListWithoutInProgressItem()
    {
        var list = new TodoList();
        var result = list.TrySetItems([new TodoDraft("A"), new TodoDraft("B", TodoStatus.Completed)]);

        Assert.False(result.IsValid);
        Assert.Equal("Tasks.Error.NoInProgress", result.ErrorKey);
    }

    [Fact]
    public void TrySetItems_RejectsMultipleInProgressItems()
    {
        var list = new TodoList();

        var result = list.TrySetItems(
        [
            new TodoDraft("A", TodoStatus.InProgress),
            new TodoDraft("B", TodoStatus.InProgress),
        ]);

        Assert.False(result.IsValid);
        Assert.Equal("Tasks.Error.MultipleInProgress", result.ErrorKey);
    }

    [Fact]
    public void TrySetItems_KeepsPreviousListOnRejection()
    {
        var list = new TodoList();
        list.TrySetItems([new TodoDraft("Bleibt", TodoStatus.InProgress)]);

        list.TrySetItems([new TodoDraft("A"), new TodoDraft("B")]);

        Assert.Single(list.Items);
        Assert.Equal("Bleibt", list.Items[0].Text);
    }

    [Fact]
    public void Clear_EmptiesListAndRaisesChanged()
    {
        var list = new TodoList();
        list.TrySetItems([new TodoDraft("A", TodoStatus.InProgress)]);
        var raised = 0;
        list.Changed += (_, _) => raised++;

        list.Clear();

        Assert.True(list.IsEmpty);
        Assert.Equal(0, list.CompletedCount);
        Assert.Null(list.InProgressItem);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Restore_RepairsInconsistentSavedList()
    {
        var list = new TodoList();

        list.Restore(
        [
            new TodoItem { Id = "1", Text = "A", Status = TodoStatus.InProgress },
            new TodoItem { Id = "2", Text = "B", Status = TodoStatus.InProgress },
            new TodoItem { Id = "3", Text = "  ", Status = TodoStatus.Pending },
            new TodoItem { Id = "", Text = "C", Status = TodoStatus.Completed },
        ]);

        Assert.Equal(3, list.TotalCount);
        Assert.Equal(TodoStatus.Pending, list.Items[1].Status);
        Assert.False(string.IsNullOrWhiteSpace(list.Items[2].Id));
        Assert.Equal(["A", "B", "C"], list.Items.Select(item => item.Text));
        Assert.Equal([0, 1, 2], list.Items.Select(item => item.Order));
    }

    [Fact]
    public void Session_RoundtripsTodoList()
    {
        var session = ChatSession.CreateEmpty("agent");
        session.Todos.TrySetItems(
        [
            new TodoDraft("Erledigt", TodoStatus.Completed),
            new TodoDraft("Läuft", TodoStatus.InProgress),
        ]);

        var document = new ChatSessionDocument
        {
            Sessions = [session],
            ActiveSessionId = session.Id,
        };

        var json = ChatSessionSerializer.Serialize(document);
        var restored = ChatSessionSerializer.Deserialize(json).Sessions[0];

        Assert.Equal(2, restored.Todos.TotalCount);
        Assert.Equal("Läuft", restored.Todos.InProgressItem?.Text);
        Assert.Equal(1, restored.Todos.CompletedCount);
        Assert.Contains("\"inProgress\"", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Session_WithoutTodoField_StartsWithEmptyList()
    {
        const string json = """
            {
              "version": 1,
              "sessions": [
                { "id": "abc", "title": "Alt", "messages": [] }
              ],
              "activeSessionId": "abc"
            }
            """;

        var session = ChatSessionSerializer.Deserialize(json).Sessions[0];

        Assert.NotNull(session.Todos);
        Assert.True(session.Todos.IsEmpty);
    }
}
