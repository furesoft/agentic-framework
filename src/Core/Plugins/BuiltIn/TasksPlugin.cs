using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.Json;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Gives the agent a visible plan: one tool that replaces the task list of the current
/// conversation, so the user can follow what still has to happen.
/// </summary>
/// <remarks>
/// <para>
/// The list is always written as a whole, never patched entry by entry. A model that can add one
/// row at a time silently produces duplicates and reordered steps; a complete list keeps the
/// visible order equal to what the model planned and lets the host check the rules on the full
/// picture (exactly one entry in progress, no empty texts, at most
/// <see cref="TodoList.MaxItems"/> entries).
/// </para>
/// <para>
/// A rejection is not an error: it comes back as a localized sentence the model can act on, and
/// the answer keeps streaming. The list itself belongs to the conversation and is reached through
/// <see cref="TodoScope"/>, so the plugin needs no state of its own.
/// </para>
/// </remarks>
public sealed class TasksPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Tasks";

    private readonly ILocalizationService? _localization;

    /// <summary>Initializes a new instance of the <see cref="TasksPlugin"/> class.</summary>
    /// <param name="localization">Source of the localized texts; optional.</param>
    public TasksPlugin(ILocalizationService? localization = null) => _localization = localization;

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.None;

    /// <summary>Replaces the task list of the current conversation.</summary>
    /// <param name="items">The complete list as a JSON array of <c>{ "text", "status" }</c> objects.</param>
    /// <returns>A localized confirmation, or a localized hint the model can correct.</returns>
    [KernelFunction("todo_write")]
    [Description("Replaces the whole task list shown to the user. Use it for work that takes several steps: write the steps down, mark exactly one as 'in_progress', and rewrite the complete list after each step (status 'completed'). Always send the entire list, never a single row.")]
    public string WriteTasks(
        [Description("Complete list as a JSON array, e.g. [{\"text\":\"Read the log\",\"status\":\"completed\"},{\"text\":\"Fix the bug\",\"status\":\"in_progress\"}]. Allowed status values: pending, in_progress, completed.")] string items,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var list = TodoScope.Current;

        if (list is null)
        {
            return Localize("Tasks.Error.NoSession", "There is no open conversation, so there is no task list to write to.");
        }

        if (!TryParse(items, out var drafts))
        {
            return Reject(
                "Tasks.Error.InvalidJson",
                "The 'items' parameter must be a JSON array of objects with 'text' and 'status'.");
        }

        var result = list.TrySetItems(drafts);

        if (!result.IsValid)
        {
            return $"{DescribeValidation(result)} {Localize("Tasks.Retry", "The list was not changed - send the complete, corrected list again.")}";
        }

        return _localization?.Get("Tasks.Written", list.CompletedCount, list.TotalCount)
            ?? $"Task list updated: {list.CompletedCount} of {list.TotalCount} done.";
    }

    /// <summary>
    /// Reads the JSON array the model sent. Unknown status words become
    /// <see cref="TodoStatus.Pending"/> instead of failing the call; a plain string element is
    /// accepted as a pending task, because that is what most models produce first.
    /// </summary>
    /// <param name="items">The raw parameter value.</param>
    /// <param name="drafts">The parsed entries.</param>
    /// <returns><see langword="true"/> when the value could be read as a list.</returns>
    private static bool TryParse(string? items, out List<TodoDraft> drafts)
    {
        drafts = [];

        if (string.IsNullOrWhiteSpace(items))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(items);

            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (var element in document.RootElement.EnumerateArray())
            {
                switch (element.ValueKind)
                {
                    case JsonValueKind.String:
                        drafts.Add(new TodoDraft(element.GetString() ?? string.Empty));
                        break;

                    case JsonValueKind.Object:
                        drafts.Add(new TodoDraft(
                            ReadText(element),
                            ParseStatus(ReadStatus(element))));
                        break;

                    default:
                        return false;
                }
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string ReadText(JsonElement element)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, "text", StringComparison.OrdinalIgnoreCase)
                || string.Equals(property.Name, "title", StringComparison.OrdinalIgnoreCase)
                || string.Equals(property.Name, "task", StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString() ?? string.Empty
                    : string.Empty;
            }
        }

        return string.Empty;
    }

    private static string? ReadStatus(JsonElement element)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, "status", StringComparison.OrdinalIgnoreCase)
                || string.Equals(property.Name, "state", StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString()
                    : null;
            }
        }

        return null;
    }

    /// <summary>Maps the words models actually use onto the three states of the list.</summary>
    /// <param name="status">The raw status word; may be <see langword="null"/>.</param>
    /// <returns>The matching state; unknown input becomes <see cref="TodoStatus.Pending"/>.</returns>
    private static TodoStatus ParseStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return TodoStatus.Pending;
        }

        var normalized = status.Trim().Replace("-", string.Empty).Replace("_", string.Empty).Replace(" ", string.Empty);

        return normalized.ToLowerInvariant() switch
        {
            "inprogress" or "active" or "started" or "running" or "doing" or "current" => TodoStatus.InProgress,
            "completed" or "complete" or "done" or "finished" or "closed" => TodoStatus.Completed,
            _ => TodoStatus.Pending,
        };
    }

    private string Reject(string key, string fallback) =>
        $"{Localize(key, fallback)} {Localize("Tasks.Retry", "The list was not changed - send the complete, corrected list again.")}";

    private string Localize(string key, string fallback) => _localization?[key] ?? fallback;

    /// <summary>Turns a rejection of the list into the sentence the model gets back.</summary>
    /// <param name="result">The rejection.</param>
    /// <returns>The localized text, with the entry position filled in where the rule names one.</returns>
    private string DescribeValidation(TodoValidationResult result)
    {
        var (key, fallback) = result.ErrorKey switch
        {
            "Tasks.Error.TooMany" => (result.ErrorKey, $"The task list may hold at most {result.ErrorArgument} entries."),
            "Tasks.Error.EmptyText" => (result.ErrorKey, $"Entry {result.ErrorArgument} has no text."),
            "Tasks.Error.NoInProgress" => (result.ErrorKey, "Exactly one task has to be 'in_progress'."),
            "Tasks.Error.MultipleInProgress" => (result.ErrorKey, "Only one task may be 'in_progress'."),
            _ => ("Tasks.Error.Empty", "The task list has to contain at least one task."),
        };

        return result.ErrorArgument is null
            ? Localize(key, fallback)
            : _localization?.Get(key, result.ErrorArgument) ?? fallback;
    }
}
