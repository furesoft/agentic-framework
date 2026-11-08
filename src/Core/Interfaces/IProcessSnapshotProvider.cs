using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>One observed process, reduced to the values a diagnosis needs.</summary>
/// <param name="Id">Process id.</param>
/// <param name="Name">Process name without the executable extension.</param>
/// <param name="WorkingSetBytes">Resident memory in bytes, or zero when it could not be read.</param>
/// <param name="CpuTime">Total processor time, or <see cref="TimeSpan.Zero"/> when unavailable.</param>
/// <param name="Title">Main window title, when the process has one.</param>
public sealed record ProcessSnapshot(
    int Id,
    string Name,
    long WorkingSetBytes,
    TimeSpan CpuTime,
    string? Title = null);

/// <summary>
/// Supplies the process list to the built-in process plugin. Split from the plugin so tests can
/// feed a fixed list and so hosts without permissions can substitute a limited source.
/// </summary>
public interface IProcessSnapshotProvider
{
    /// <summary>Gets a snapshot of the currently running processes.</summary>
    /// <returns>The processes that could be read; inaccessible ones are skipped.</returns>
    IReadOnlyList<ProcessSnapshot> GetSnapshots();
}
