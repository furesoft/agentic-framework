using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Owns the trigger list: every write goes straight into the settings file and reloads the
/// scheduler, so an automation is live the moment the user saves it.
/// </summary>
public sealed class TriggerService : ITriggerService
{
    private readonly IAppSettingsService _settings;
    private readonly ITriggerScheduler _scheduler;

    /// <summary>Initializes a new instance of the <see cref="TriggerService"/> class.</summary>
    public TriggerService(IAppSettingsService settings, ITriggerScheduler scheduler)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(scheduler);

        _settings = settings;
        _scheduler = scheduler;
    }

    /// <inheritdoc />
    public event EventHandler? Changed;

    /// <inheritdoc />
    public IReadOnlyList<AgentTrigger> GetAll() => _settings.Current.Triggers;

    /// <inheritdoc />
    public AgentTrigger? Find(string triggerId) =>
        string.IsNullOrWhiteSpace(triggerId)
            ? null
            : GetAll().FirstOrDefault(trigger =>
                string.Equals(trigger.Id, triggerId, StringComparison.OrdinalIgnoreCase));

    /// <inheritdoc />
    public AgentTrigger Add(AgentTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        if (string.IsNullOrWhiteSpace(trigger.Id))
        {
            trigger.Id = Guid.NewGuid().ToString("N");
        }

        _settings.Current.Triggers.Add(trigger);
        Save();

        return trigger;
    }

    /// <inheritdoc />
    public bool Update(AgentTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        var existing = Find(trigger.Id);

        if (existing is null)
        {
            return false;
        }

        var list = _settings.Current.Triggers;
        var index = list.IndexOf(existing);
        list[index] = trigger;
        Save();

        return true;
    }

    /// <inheritdoc />
    public bool Remove(string triggerId)
    {
        var existing = Find(triggerId);

        if (existing is null)
        {
            return false;
        }

        _settings.Current.Triggers.Remove(existing);
        Save();

        return true;
    }

    /// <inheritdoc />
    public Task<TriggerRunRecord?> RunNowAsync(
        string triggerId,
        CancellationToken cancellationToken = default) =>
        _scheduler.RunNowAsync(triggerId, cancellationToken);

    private void Save()
    {
        _settings.Save();
        _scheduler.Reload();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
