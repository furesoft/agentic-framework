using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Services;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The scheduling plugin is the only way an agent can create automation on its own, so the tests
/// cover the whole path from natural language to the stored trigger.
/// </summary>
public sealed class SchedulingPluginTests
{
    [Fact]
    public void Permissions_RequireScheduling()
    {
        var plugin = CreatePlugin(out _);

        Assert.Equal(PluginPermission.Scheduling, plugin.Permissions);
    }

    [Fact]
    public void ScheduleTask_StoresScheduleTriggerWithConvertedCron()
    {
        var plugin = CreatePlugin(out var triggers);

        var result = plugin.ScheduleTask("Tagesbericht", "Fasse die Mails zusammen.", "jeden Werktag um 9:00");

        var trigger = Assert.Single(triggers.GetAll());
        Assert.Equal("Tagesbericht", trigger.Name);
        Assert.Equal("Fasse die Mails zusammen.", trigger.Prompt);
        Assert.Equal(TriggerKind.Schedule, trigger.Kind);
        Assert.Equal("0 9 * * 1-5", trigger.CronExpression);
        Assert.Equal(TriggerConfirmationMode.Notify, trigger.ConfirmationMode);
        Assert.True(trigger.IsEnabled);
        Assert.Contains("Scheduling.Created", result, StringComparison.Ordinal);
    }

    [Fact]
    public void ScheduleTask_AcceptsCronExpression()
    {
        var plugin = CreatePlugin(out var triggers);

        plugin.ScheduleTask("Stündlich", "Prüfe den Status.", "0 * * * *");

        Assert.Equal("0 * * * *", Assert.Single(triggers.GetAll()).CronExpression);
    }

    [Theory]
    [InlineData("silent", TriggerConfirmationMode.Silent)]
    [InlineData("confirm", TriggerConfirmationMode.Confirm)]
    [InlineData("notify", TriggerConfirmationMode.Notify)]
    [InlineData(null, TriggerConfirmationMode.Notify)]
    [InlineData("unbekannt", TriggerConfirmationMode.Notify)]
    public void ScheduleTask_MapsConfirmationMode(string? mode, TriggerConfirmationMode expected)
    {
        var plugin = CreatePlugin(out var triggers);

        plugin.ScheduleTask("Task", "Prompt", "täglich um 7 Uhr", mode);

        Assert.Equal(expected, Assert.Single(triggers.GetAll()).ConfirmationMode);
    }

    [Fact]
    public void ScheduleTask_ReplacesTaskWithSameNameInsteadOfDuplicating()
    {
        var plugin = CreatePlugin(out var triggers);

        plugin.ScheduleTask("Bericht", "Erster Prompt", "täglich um 7 Uhr");
        plugin.ScheduleTask("bericht", "Zweiter Prompt", "täglich um 8 Uhr");

        var trigger = Assert.Single(triggers.GetAll());
        Assert.Equal("Zweiter Prompt", trigger.Prompt);
        Assert.Equal("0 8 * * *", trigger.CronExpression);
    }

    [Fact]
    public void ScheduleTask_RejectsUnparsableSchedule()
    {
        var plugin = CreatePlugin(out var triggers);

        var result = plugin.ScheduleTask("Task", "Prompt", "irgendwann später mal");

        Assert.Empty(triggers.GetAll());
        Assert.Contains("Scheduling.Error.InvalidSchedule", result, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "Prompt")]
    [InlineData("Name", " ")]
    public void ScheduleTask_RejectsMissingInput(string name, string prompt)
    {
        var plugin = CreatePlugin(out var triggers);

        var result = plugin.ScheduleTask(name, prompt, "täglich um 7 Uhr");

        Assert.Empty(triggers.GetAll());
        Assert.Contains("Scheduling.Error.MissingInput", result, StringComparison.Ordinal);
    }

    [Fact]
    public void ListTasks_ReportsNameScheduleAndPrompt()
    {
        var plugin = CreatePlugin(out _);
        plugin.ScheduleTask("Bericht", "Fasse zusammen.", "täglich um 7 Uhr");
        plugin.ScheduleTask("Check", "Prüfe alles.", "alle 15 Minuten");

        var result = plugin.ListTasks();

        Assert.Contains("Bericht", result, StringComparison.Ordinal);
        Assert.Contains("0 7 * * *", result, StringComparison.Ordinal);
        Assert.Contains("*/15 * * * *", result, StringComparison.Ordinal);
        Assert.Contains("Fasse zusammen.", result, StringComparison.Ordinal);
    }

    [Fact]
    public void ListTasks_ReturnsHintWhenEmpty()
    {
        var plugin = CreatePlugin(out _);

        Assert.Equal("Scheduling.Empty", plugin.ListTasks());
    }

    [Fact]
    public void DeleteTask_RemovesTriggerByNameIgnoringCase()
    {
        var plugin = CreatePlugin(out var triggers);
        plugin.ScheduleTask("Bericht", "Fasse zusammen.", "täglich um 7 Uhr");

        var result = plugin.DeleteTask("BERICHT");

        Assert.Empty(triggers.GetAll());
        Assert.Contains("Scheduling.Deleted", result, StringComparison.Ordinal);
    }

    [Fact]
    public void DeleteTask_ReportsUnknownName()
    {
        var plugin = CreatePlugin(out _);

        var result = plugin.DeleteTask("GibtEsNicht");

        Assert.Contains("Scheduling.NotFound", result, StringComparison.Ordinal);
    }

    [Fact]
    public void DeleteTask_RejectsEmptyName()
    {
        var plugin = CreatePlugin(out _);

        Assert.Equal("Scheduling.Error.MissingInput", plugin.DeleteTask("  "));
    }

    private static SchedulingPlugin CreatePlugin(out InMemoryTriggerService triggers)
    {
        triggers = new InMemoryTriggerService();

        var plugin = new SchedulingPlugin(
            triggers,
            new ScheduleExpressionParser(),
            new EchoLocalizationService());

        return plugin;
    }

    /// <summary>Localization stub that keeps the key so assertions stay language independent.</summary>
    private sealed class EchoLocalizationService : ILocalizationService
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler<CultureChangedEventArgs>? CultureChanged;

        public string this[string key] => key;

        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;

        public IReadOnlyList<CultureInfo> AvailableCultures => [CultureInfo.InvariantCulture];

        public void SetCulture(string cultureName)
        {
        }

        public void SetCulture(CultureInfo culture) => CultureChanged?.Invoke(
            this,
            new CultureChangedEventArgs(culture));

        public string Get(string key, params object?[] arguments) =>
            arguments.Length == 0
                ? key
                : key + ":" + string.Join(",", arguments);
    }

    /// <summary>In-memory trigger list; saving is a no-op because nothing is scheduled here.</summary>
    private sealed class InMemoryTriggerService : ITriggerService
    {
        private readonly List<AgentTrigger> _triggers = [];

        public event EventHandler? Changed;

        public IReadOnlyList<AgentTrigger> GetAll() => [.. _triggers];

        public AgentTrigger? Find(string triggerId) =>
            _triggers.FirstOrDefault(trigger => trigger.Id == triggerId);

        public AgentTrigger Add(AgentTrigger trigger)
        {
            _triggers.Add(trigger);
            Changed?.Invoke(this, EventArgs.Empty);
            return trigger;
        }

        public bool Update(AgentTrigger trigger)
        {
            var index = _triggers.FindIndex(existing => existing.Id == trigger.Id);
            if (index < 0)
            {
                return false;
            }

            _triggers[index] = trigger;
            Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public bool Remove(string triggerId)
        {
            var removed = _triggers.RemoveAll(trigger => trigger.Id == triggerId) > 0;
            if (removed)
            {
                Changed?.Invoke(this, EventArgs.Empty);
            }

            return removed;
        }

        public Task<TriggerRunRecord?> RunNowAsync(string triggerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<TriggerRunRecord?>(null);
    }
}
