using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The <c>todo_write</c> tool is the only way the agent can change the visible task list, so the
/// rules of the list (one entry in progress, no empty texts, whole-list replacement) are checked
/// through the tool itself.
/// </summary>
public sealed class TasksPluginTests
{
    [Fact]
    public void WriteTasks_FillsTheListOfTheCurrentConversation()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();

        using (TodoScope.Begin(list))
        {
            var reply = plugin.WriteTasks("""
                [
                  { "text": "Read the log", "status": "completed" },
                  { "text": "Fix the bug", "status": "in_progress" }
                ]
                """);

            Assert.Contains("1", reply, StringComparison.Ordinal);
        }

        Assert.Equal(["Read the log", "Fix the bug"], list.Items.Select(item => item.Text));
        Assert.Equal(TodoStatus.Completed, list.Items[0].Status);
        Assert.Equal(TodoStatus.InProgress, list.Items[1].Status);
    }

    [Fact]
    public void WriteTasks_KeepsTheOrderOfTheInput()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();

        using (TodoScope.Begin(list))
        {
            plugin.WriteTasks("""
                [
                  { "text": "First", "status": "in_progress" },
                  { "text": "Second" },
                  { "text": "Third" }
                ]
                """);
        }

        Assert.Equal(["First", "Second", "Third"], list.Items.Select(item => item.Text));
        Assert.Equal([0, 1, 2], list.Items.Select(item => item.Order));
    }

    [Fact]
    public void WriteTasks_ReplacesTheWholeList()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();

        using (TodoScope.Begin(list))
        {
            plugin.WriteTasks("""[{ "text": "Old step", "status": "in_progress" }]""");
            plugin.WriteTasks("""[{ "text": "New step", "status": "in_progress" }]""");
        }

        Assert.Equal("New step", Assert.Single(list.Items).Text);
    }

    [Theory]
    [InlineData("in_progress", TodoStatus.InProgress)]
    [InlineData("InProgress", TodoStatus.InProgress)]
    [InlineData("active", TodoStatus.InProgress)]
    [InlineData("working on it", TodoStatus.Pending)]
    [InlineData("completed", TodoStatus.Completed)]
    [InlineData("done", TodoStatus.Completed)]
    [InlineData("finished", TodoStatus.Completed)]
    [InlineData("pending", TodoStatus.Pending)]
    [InlineData("something else", TodoStatus.Pending)]
    [InlineData(null, TodoStatus.Pending)]
    public void WriteTasks_NormalizesTheStatusWords(string? status, TodoStatus expected)
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();
        var statusJson = status is null ? string.Empty : $"\"status\": \"{status}\",";

        // The list always needs exactly one entry in progress, so the row under test gets a
        // companion that holds that role whenever the expected state is something else.
        var companion = expected == TodoStatus.InProgress
            ? "{ \"text\": \"Companion\", \"status\": \"pending\" }"
            : "{ \"text\": \"Companion\", \"status\": \"in_progress\" }";

        var json = "[{ " + statusJson + "\"text\": \"Only step\" }, " + companion + "]";

        using (TodoScope.Begin(list))
        {
            plugin.WriteTasks(json);
        }

        Assert.Equal(expected, list.Items[0].Status);
    }

    [Fact]
    public void WriteTasks_AcceptsPlainStrings()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();

        using (TodoScope.Begin(list))
        {
            plugin.WriteTasks("""["Read the log", { "text": "Fix the bug", "status": "in_progress" }]""");
        }

        Assert.Equal("Read the log", list.Items[0].Text);
        Assert.Equal(TodoStatus.Pending, list.Items[0].Status);
        Assert.Equal(TodoStatus.InProgress, list.Items[1].Status);
    }

    [Fact]
    public void WriteTasks_RejectsTwoEntriesInProgress_AndKeepsThePreviousList()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();

        using (TodoScope.Begin(list))
        {
            plugin.WriteTasks("""[{ "text": "Keep me", "status": "in_progress" }]""");

            var reply = plugin.WriteTasks("""
                [
                  { "text": "One", "status": "in_progress" },
                  { "text": "Two", "status": "in_progress" }
                ]
                """);

            Assert.Contains("in_progress", reply, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Equal("Keep me", Assert.Single(list.Items).Text);
    }

    [Fact]
    public void WriteTasks_RejectsAListWithoutAnEntryInProgress()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();

        using (TodoScope.Begin(list))
        {
            var reply = plugin.WriteTasks("""[{ "text": "Idle", "status": "pending" }]""");

            Assert.Contains("in_progress", reply, StringComparison.OrdinalIgnoreCase);
        }

        Assert.True(list.IsEmpty);
    }

    [Fact]
    public void WriteTasks_RejectsAnEntryWithoutText_NamingItsPosition()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();

        using (TodoScope.Begin(list))
        {
            var reply = plugin.WriteTasks("""
                [
                  { "text": "Ok", "status": "in_progress" },
                  { "text": "   " }
                ]
                """);

            Assert.Contains("2", reply, StringComparison.Ordinal);
        }

        Assert.True(list.IsEmpty);
    }

    [Fact]
    public void WriteTasks_RejectsMoreThanTwentyEntries()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();
        var items = string.Join(
            ",",
            Enumerable.Range(1, TodoList.MaxItems + 1).Select(index =>
                index == 1
                    ? $$"""{ "text": "Step {{index}}", "status": "in_progress" }"""
                    : $$"""{ "text": "Step {{index}}" }"""));

        using (TodoScope.Begin(list))
        {
            var reply = plugin.WriteTasks($"[{items}]");

            Assert.Contains(TodoList.MaxItems.ToString(System.Globalization.CultureInfo.InvariantCulture), reply, StringComparison.Ordinal);
        }

        Assert.True(list.IsEmpty);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "text": "object, not array" }""")]
    [InlineData("""[1, 2, 3]""")]
    public void WriteTasks_RejectsUnreadableInput(string items)
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();
        var empty = string.Empty;

        using (TodoScope.Begin(list))
        {
            var reply = plugin.WriteTasks(items);
            empty = reply;
        }

        Assert.False(string.IsNullOrWhiteSpace(empty));
        Assert.True(list.IsEmpty);
    }

    [Fact]
    public void WriteTasks_WithoutAConversation_ReportsThatThereIsNoList()
    {
        var plugin = new TasksPlugin();

        // No scope: the tool must answer instead of throwing, so the answer keeps streaming.
        var reply = plugin.WriteTasks("""[{ "text": "Orphan", "status": "in_progress" }]""");

        Assert.Contains("task list", reply, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WriteTasks_ReportsHowManyEntriesAreDone()
    {
        var plugin = new TasksPlugin();
        var list = new TodoList();
        var reply = string.Empty;

        using (TodoScope.Begin(list))
        {
            reply = plugin.WriteTasks("""
                [
                  { "text": "One", "status": "completed" },
                  { "text": "Two", "status": "completed" },
                  { "text": "Three", "status": "in_progress" }
                ]
                """);
        }

        Assert.Contains("2", reply, StringComparison.Ordinal);
        Assert.Contains("3", reply, StringComparison.Ordinal);
    }

    [Fact]
    public void TasksPlugin_IsRegisteredAsABuiltInPlugin()
    {
        Assert.Contains(BuiltInPlugins.TasksPluginName, BuiltInPlugins.KnownNames);

        var plugins = BuiltInPlugins.Create(new FakeAppSettingsService());

        Assert.Contains(
            plugins,
            entry => string.Equals(entry.Name, BuiltInPlugins.TasksPluginName, StringComparison.Ordinal));
    }

    private sealed class FakeAppSettingsService : IAppSettingsService
    {
        public AppSettings Current { get; } = new();

        public string SettingsPath => Path.Combine(Path.GetTempPath(), "fake-appsettings.user.json");

        public void Load()
        {
        }

        public void Save()
        {
        }
    }
}
