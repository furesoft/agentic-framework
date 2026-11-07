namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>Operating system and runtime information of the machine.</summary>
public sealed record SystemOsInfo(
    string Description,
    string Architecture,
    string Runtime,
    string MachineName,
    string UserName);

/// <summary>Processor information of the machine.</summary>
public sealed record SystemCpuInfo(
    int LogicalProcessorCount,
    string ProcessArchitecture,
    string? ModelName);

/// <summary>Memory information of the machine.</summary>
public sealed record SystemMemoryInfo(
    long TotalAvailableBytes,
    long WorkingSetBytes,
    long ManagedHeapBytes);
