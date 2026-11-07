using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Provides basic information about the machine, operating system and processor.
/// Works cross-platform without WMI and without additional NuGet packages.
/// </summary>
public sealed class SystemInfoPlugin
{
    /// <summary>Operating system, architecture, runtime and machine name.</summary>
    [KernelFunction("get_operating_system")]
    [Description("Returns operating system description, OS architecture, .NET runtime version, machine name and user name.")]
    public SystemOsInfo GetOperatingSystem()
    {
        return new SystemOsInfo(
            Description: RuntimeInformation.OSDescription,
            Architecture: RuntimeInformation.OSArchitecture.ToString(),
            Runtime: RuntimeInformation.FrameworkDescription,
            MachineName: Environment.MachineName,
            UserName: Environment.UserName);
    }

    /// <summary>Logical processor count, process architecture and processor model (best effort).</summary>
    [KernelFunction("get_cpu_info")]
    [Description("Returns the number of logical processors, the process architecture and the CPU model name when it can be detected.")]
    public SystemCpuInfo GetCpuInfo()
    {
        return new SystemCpuInfo(
            LogicalProcessorCount: Environment.ProcessorCount,
            ProcessArchitecture: RuntimeInformation.ProcessArchitecture.ToString(),
            ModelName: TryGetProcessorName());
    }

    /// <summary>Available memory, working set and managed heap in bytes.</summary>
    [KernelFunction("get_memory_info")]
    [Description("Returns the available physical memory, the current process working set and the managed heap size in bytes.")]
    public SystemMemoryInfo GetMemoryInfo()
    {
        return new SystemMemoryInfo(
            TotalAvailableBytes: GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            WorkingSetBytes: Environment.WorkingSet,
            ManagedHeapBytes: GC.GetTotalMemory(forceFullCollection: false));
    }

    /// <summary>
    /// Detects the processor name without WMI: Windows via the <c>PROCESSOR_IDENTIFIER</c>
    /// environment variable, Linux via <c>/proc/cpuinfo</c>. Otherwise <c>null</c>.
    /// </summary>
    private static string? TryGetProcessorName()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var identifier = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER");
                return string.IsNullOrWhiteSpace(identifier) ? null : identifier.Trim();
            }

            if (OperatingSystem.IsLinux() && File.Exists("/proc/cpuinfo"))
            {
                foreach (var line in File.ReadLines("/proc/cpuinfo"))
                {
                    if (line.StartsWith("model name", StringComparison.OrdinalIgnoreCase))
                    {
                        var separatorIndex = line.IndexOf(':');
                        if (separatorIndex >= 0 && separatorIndex < line.Length - 1)
                        {
                            return line[(separatorIndex + 1)..].Trim();
                        }
                    }
                }
            }
        }
        catch (Exception exception) when (exception is IOException
                                              or UnauthorizedAccessException
                                              or SecurityException
                                              or PlatformNotSupportedException)
        {
            // The processor name is optional — a failure must not break the system query.
        }

        return null;
    }
}
