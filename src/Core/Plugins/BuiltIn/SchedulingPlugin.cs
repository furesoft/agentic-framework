using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Lets an agent manage its own recurring tasks: it can create, list and delete triggers that run a
/// prompt on a cron schedule. The schedule is given in natural language, which keeps the model from
/// having to construct cron expressions by hand.
/// </summary>
/// <remarks>
/// Cron stays the only persisted format. The plugin only translates the request into a
/// five-field expression; scheduling and execution stay in <see cref="ITriggerService"/> and the
/// regular chat path, so permissions and approval levels keep applying to every run.
/// </remarks>
public sealed class SchedulingPlugin : IPluginPermissions
{
    /// <summary>Registration name of the plugin.</summary>
    public const string PluginName = "Scheduling";

    private readonly ITriggerService _triggers;
    private readonly IScheduleExpressionParser _parser;
    private readonly ILocalizationService _localization;

    /// <summary>Initializes a new instance of the <see cref="SchedulingPlugin"/> class.</summary>
    /// <param name="triggers">Read/write facade for the stored triggers.</param>
    /// <param name="parser">Turns natural language into a cron expression.</param>
    /// <param name="localization">Source of the localized result texts.</param>
    public SchedulingPlugin(
        ITriggerService triggers,
        IScheduleExpressionParser parser,
        ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(triggers);
        ArgumentNullException.ThrowIfNull(parser);
        ArgumentNullException.ThrowIfNull(localization);

        _triggers = triggers;
        _parser = parser;
        _localization = localization;
    }

    /// <inheritdoc />
    public PluginPermission Permissions => PluginPermission.Scheduling;

    /// <summary>
    /// Creates or replaces a scheduled task.
    /// </summary>
    /// <param name="name">Name of the task; also the identifier the other functions use.</param>
    /// <param name="prompt">Prompt sent to the agent when the task fires.</param>
    /// <param name="when">Schedule in natural language or as a five-field cron expression.</param>
    /// <param name="confirmationMode">
    /// <c>notify</c> (default) tells the user before the run, <c>confirm</c> waits for the approval,
    /// <c>silent</c> runs without asking.
    /// </param>
    /// <returns>A localized confirmation or the reason the schedule was rejected.</returns>
    [KernelFunction("schedule_task")]
    [Description("Creates or replaces a recurring task that runs a prompt on a schedule. Describe the schedule in natural language, for example 'every weekday at 9:00' or 'every 30 minutes'. The result confirms the stored cron expression or explains why the schedule was rejected.")]
    public string ScheduleTask(
        [Description("Short, unique name of the task.")] string name,
        [Description("Prompt that is sent to the agent each time the task fires.")] string prompt,
        [Description("When the task should run, in natural language or as a cron expression.")] string when,
        [Description("Before the run: 'notify' tells the user, 'confirm' waits for approval, 'silent' runs without asking.")] string? confirmationMode = null)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(prompt))
        {
            return _localization["Scheduling.Error.MissingInput"];
        }

        var parsed = _parser.Parse(when, CultureInfo.CurrentCulture);
        if (!parsed.IsSuccess || string.IsNullOrWhiteSpace(parsed.CronExpression))
        {
            var detail = parsed.FailureKey is null ? string.Empty : _localization[parsed.FailureKey];
            return string.Format(
                CultureInfo.CurrentCulture,
                _localization["Scheduling.Error.InvalidSchedule"],
                detail);
        }

        var mode = ParseMode(confirmationMode);
        var trimmedName = name.Trim();
        var existing = _triggers
            .GetAll()
            .FirstOrDefault(trigger => string.Equals(trigger.Name, trimmedName, StringComparison.OrdinalIgnoreCase));

        var trigger = existing ?? new AgentTrigger { Name = trimmedName };
        trigger.Kind = TriggerKind.Schedule;
        trigger.Prompt = prompt.Trim();
        trigger.CronExpression = parsed.CronExpression;
        trigger.ConfirmationMode = mode;
        trigger.IsEnabled = true;

        if (existing is null)
        {
            _triggers.Add(trigger);
        }
        else
        {
            _triggers.Update(trigger);
        }

        return string.Format(
            CultureInfo.CurrentCulture,
            _localization["Scheduling.Created"],
            trimmedName,
            ScheduleDescriptionFormatter.Format(parsed.CronExpression, _localization),
            parsed.CronExpression);
    }

    /// <summary>Lists the scheduled tasks the agent manages.</summary>
    /// <returns>One line per task with its name, schedule and prompt; a localized note when empty.</returns>
    [KernelFunction("list_tasks")]
    [Description("Lists the recurring tasks with their schedule and prompt. Use it before creating a task that might already exist, and when the user asks what is scheduled.")]
    public string ListTasks()
    {
        var triggers = _triggers
            .GetAll()
            .Where(static trigger => trigger.Kind == TriggerKind.Schedule)
            .ToList();

        if (triggers.Count == 0)
        {
            return _localization["Scheduling.Empty"];
        }

        var builder = new StringBuilder();
        foreach (var trigger in triggers)
        {
            builder
                .Append("- ")
                .Append(trigger.Name)
                .Append(" | ")
                .Append(trigger.CronExpression ?? string.Empty)
                .Append(" | ")
                .Append(trigger.IsEnabled ? "enabled" : "disabled")
                .Append(" | ")
                .AppendLine(trigger.Prompt);
        }

        return builder.ToString().TrimEnd();
    }

    /// <summary>Deletes a scheduled task.</summary>
    /// <param name="name">Name of the task to delete.</param>
    /// <returns>A localized confirmation or the reason nothing was deleted.</returns>
    [KernelFunction("delete_task")]
    [Description("Deletes a recurring task by name. Use list_tasks first when the exact name is unknown.")]
    public string DeleteTask([Description("Name of the task to delete.")] string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return _localization["Scheduling.Error.MissingInput"];
        }

        var trimmedName = name.Trim();
        var existing = _triggers
            .GetAll()
            .FirstOrDefault(trigger => string.Equals(trigger.Name, trimmedName, StringComparison.OrdinalIgnoreCase));

        if (existing is null)
        {
            return string.Format(CultureInfo.CurrentCulture, _localization["Scheduling.NotFound"], trimmedName);
        }

        _triggers.Remove(existing.Id);
        return string.Format(CultureInfo.CurrentCulture, _localization["Scheduling.Deleted"], trimmedName);
    }

    private static TriggerConfirmationMode ParseMode(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "silent" => TriggerConfirmationMode.Silent,
            "confirm" => TriggerConfirmationMode.Confirm,
            _ => TriggerConfirmationMode.Notify,
        };
}
