using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Runtime.Versioning;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Microsoft.Win32;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Reads the installed programs from the Windows uninstall registry keys. Entries the user would not
/// call a program — system components, updates, patches and rows without a display name — are
/// filtered out, and duplicates caused by the 32- and 64-bit views are collapsed.
/// </summary>
/// <remarks>
/// The registry is used instead of the WMI class <c>Win32_Product</c>: the WMI query triggers an MSI
/// consistency check, can take minutes and changes machine state. Registry reads are fast and
/// side-effect free. Other platforms have no equivalent catalog here, so the list stays empty.
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed class SystemInstalledProgramProvider : IInstalledProgramProvider
{
    private const string UninstallKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";

    private static readonly (RegistryHive Hive, RegistryView View)[] Sources =
    [
        (RegistryHive.LocalMachine, RegistryView.Registry64),
        (RegistryHive.LocalMachine, RegistryView.Registry32),
        (RegistryHive.CurrentUser, RegistryView.Default),
        (RegistryHive.CurrentUser, RegistryView.Registry32),
    ];

    private static readonly string[] UpdateReleaseTypes =
    [
        "Security Update",
        "Update Rollup",
        "Hotfix",
        "ServicePack",
        "Update",
    ];

    /// <inheritdoc />
    public IReadOnlyList<InstalledProgram> GetPrograms()
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        // Name and version identify a program well enough to collapse the 32-/64-bit duplicates.
        var programs = new Dictionary<string, InstalledProgram>(StringComparer.OrdinalIgnoreCase);

        foreach (var (hive, view) in Sources)
        {
            try
            {
                using var root = RegistryKey.OpenBaseKey(hive, view);
                using var uninstall = root.OpenSubKey(UninstallKeyPath);

                if (uninstall is null)
                {
                    continue;
                }

                foreach (var entry in ReadEntries(uninstall))
                {
                    var key = string.Join('|', entry.Name, entry.Version);
                    programs[key] = entry;
                }
            }
            catch (Exception ex) when (ex is SecurityException
                or UnauthorizedAccessException
                or IOException
                or PlatformNotSupportedException)
            {
                // A hive or view that cannot be opened simply contributes nothing.
            }
        }

        return programs.Values
            .OrderBy(static entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static IEnumerable<InstalledProgram> ReadEntries(RegistryKey uninstall)
    {
        foreach (var subKeyName in uninstall.GetSubKeyNames())
        {
            InstalledProgram? entry = null;

            try
            {
                using var subKey = uninstall.OpenSubKey(subKeyName);
                entry = ReadEntry(subKey);
            }
            catch (Exception ex) when (ex is SecurityException
                or UnauthorizedAccessException
                or IOException)
            {
                // Unreadable entries are skipped rather than failing the whole list.
            }

            if (entry is not null)
            {
                yield return entry;
            }
        }
    }

    private static InstalledProgram? ReadEntry(RegistryKey? subKey)
    {
        if (subKey is null)
        {
            return null;
        }

        var name = ReadString(subKey, "DisplayName");
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        // A system component, an update or a patch is not what the user means by "installed program".
        if (ReadInt(subKey, "SystemComponent") == 1
            || !string.IsNullOrWhiteSpace(ReadString(subKey, "ParentKeyName"))
            || UpdateReleaseTypes.Contains(ReadString(subKey, "ReleaseType"), StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        return new InstalledProgram(
            name.Trim(),
            ReadString(subKey, "DisplayVersion"),
            ReadString(subKey, "Publisher"),
            FormatInstallDate(ReadString(subKey, "InstallDate")),
            ReadEstimatedSize(subKey));
    }

    private static string? ReadString(RegistryKey subKey, string valueName)
    {
        var value = subKey.GetValue(valueName) as string;
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static int? ReadInt(RegistryKey subKey, string valueName)
        => subKey.GetValue(valueName) is int value ? value : null;

    private static long? ReadEstimatedSize(RegistryKey subKey)
    {
        var kilobytes = ReadInt(subKey, "EstimatedSize");
        return kilobytes is > 0 ? kilobytes.Value * 1024L : null;
    }

    /// <summary>Turns the installer's <c>yyyyMMdd</c> value into an ISO date; unknown stays empty.</summary>
    private static string? FormatInstallDate(string? raw)
    {
        if (raw is null || !DateTime.TryParseExact(
                raw,
                "yyyyMMdd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return raw;
        }

        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
