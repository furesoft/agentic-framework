namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>Betriebssystem- und Laufzeitinformationen des Rechners.</summary>
public sealed record SystemOsInfo(
    string Description,
    string Architecture,
    string Runtime,
    string MachineName,
    string UserName);

/// <summary>Prozessorinformationen des Rechners.</summary>
public sealed record SystemCpuInfo(
    int LogicalProcessorCount,
    string ProcessArchitecture,
    string? ModelName);

/// <summary>Arbeitsspeicherinformationen des Rechners.</summary>
public sealed record SystemMemoryInfo(
    long TotalAvailableBytes,
    long WorkingSetBytes,
    long ManagedHeapBytes);
