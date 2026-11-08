using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Reads and writes the configured triggers and keeps the scheduler in sync. Every change is saved
/// and takes effect immediately, so the management page never has to restart anything.
/// </summary>
public interface ITriggerService
{
    /// <summary>Raised after the list changed.</summary>
    event EventHandler? Changed;

    /// <summary>Gets the triggers in file order.</summary>
    IReadOnlyList<AgentTrigger> GetAll();

    /// <summary>Gets the trigger with the given identifier.</summary>
    /// <param name="triggerId">Identifier of the trigger.</param>
    AgentTrigger? Find(string triggerId);

    /// <summary>Adds a trigger, saves and reloads the scheduler.</summary>
    /// <param name="trigger">The trigger to add; its identifier is kept when it is not empty.</param>
    /// <returns>The stored trigger.</returns>
    AgentTrigger Add(AgentTrigger trigger);

    /// <summary>Overwrites a trigger with the same identifier.</summary>
    /// <param name="trigger">The new state.</param>
    /// <returns><see langword="true"/> when a trigger was replaced.</returns>
    bool Update(AgentTrigger trigger);

    /// <summary>Removes a trigger.</summary>
    /// <param name="triggerId">Identifier of the trigger.</param>
    /// <returns><see langword="true"/> when a trigger was removed.</returns>
    bool Remove(string triggerId);

    /// <summary>Runs a trigger immediately.</summary>
    /// <param name="triggerId">Identifier of the trigger.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    Task<TriggerRunRecord?> RunNowAsync(string triggerId, CancellationToken cancellationToken = default);
}
