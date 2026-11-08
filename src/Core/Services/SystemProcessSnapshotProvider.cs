using System;
using System.Collections.Generic;
using System.Diagnostics;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Reads the process list from the operating system. Processes that vanish or that the current user
/// may not inspect are skipped instead of failing the whole snapshot.
/// </summary>
public sealed class SystemProcessSnapshotProvider : IProcessSnapshotProvider
{
    /// <inheritdoc />
    public IReadOnlyList<ProcessSnapshot> GetSnapshots()
    {
        var result = new List<ProcessSnapshot>();

        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try
                {
                    result.Add(new ProcessSnapshot(
                        process.Id,
                        process.ProcessName,
                        process.WorkingSet64,
                        process.TotalProcessorTime,
                        process.MainWindowTitle));
                }
                catch (Exception ex) when (ex is InvalidOperationException
                    or System.ComponentModel.Win32Exception
                    or NotSupportedException)
                {
                    // Access denied or the process already exited; it simply does not appear.
                }
            }
        }

        return result;
    }
}
