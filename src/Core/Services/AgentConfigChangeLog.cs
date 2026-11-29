using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

public sealed class AgentConfigChangeLog : IAgentConfigChangeLog
{
    private readonly Lock _sync = new();
    private readonly List<AgentConfigChangeRecord> _records = [];

    public IReadOnlyList<AgentConfigChangeRecord> Records
    {
        get
        {
            lock (_sync)
            {
                return [.. _records];
            }
        }
    }

    public void Add(AgentConfigChangeRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        lock (_sync)
        {
            _records.Add(record);
        }
    }
}
