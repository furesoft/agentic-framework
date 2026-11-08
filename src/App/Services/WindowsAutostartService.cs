using System;
using System.IO;
using Microsoft.Win32;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Services;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Registers the application in the per-user <c>Run</c> key of the Windows registry.
/// </summary>
/// <remarks>
/// The per-user key is used on purpose: it needs no elevation and no installer, so the switch in
/// the settings page works for portable builds as well. Every member is guarded by
/// <see cref="OperatingSystem.IsWindows"/> so the type can be registered unconditionally.
/// </remarks>
public sealed class WindowsAutostartService : IAutostartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    // Stable value name: a second entry would leave a duplicate behind after a rename.
    private const string ValueName = "AvaloniaAgentWorkspace";

    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public bool IsEnabled
    {
        get
        {
            if (!OperatingSystem.IsWindows())
            {
                return false;
            }

            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);

                return key?.GetValue(ValueName) is string value && value.Length > 0;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
                // A locked-down policy can deny reading the key; treat it as "not registered".
                return false;
            }
        }
    }

    /// <inheritdoc />
    public void SetEnabled(bool enabled, bool startMinimized)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("The autostart registry key could not be opened.");

        if (!enabled)
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
            return;
        }

        key.SetValue(
            ValueName,
            AutostartCommand.Build(ResolveExecutablePath(), startMinimized),
            RegistryValueKind.String);
    }

    /// <summary>
    /// Gets the executable the autostart entry launches. Under Velopack the running process lives in
    /// the versioned payload folder; the launcher in <c>current</c> keeps the same path across
    /// updates, so the registry value stays valid without being rewritten.
    /// </summary>
    private static string ResolveExecutablePath()
    {
        var path = Environment.ProcessPath;

        if (string.IsNullOrWhiteSpace(path))
        {
            throw new InvalidOperationException("The path of the running executable is unknown.");
        }

        return path;
    }
}
