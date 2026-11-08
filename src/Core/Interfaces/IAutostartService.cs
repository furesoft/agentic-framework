namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Keeps the operating system's start-on-login entry in sync with the settings page.
/// </summary>
/// <remarks>
/// Implemented once per platform: Windows writes a value below
/// <c>HKCU\Software\Microsoft\Windows\CurrentVersion\Run</c>, everything else uses
/// <see cref="AvaloniaAgentWorkspace.Core.Services.NullAutostartService"/> and reports
/// <see cref="IsSupported"/> as <see langword="false"/>, so the settings page can hide the section
/// instead of offering a switch that does nothing.
/// </remarks>
public interface IAutostartService
{
    /// <summary>Gets a value indicating whether the current platform supports an autostart entry.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether an autostart entry currently exists.</summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Creates or removes the autostart entry.
    /// </summary>
    /// <param name="enabled">Whether the application should start with the operating system.</param>
    /// <param name="startMinimized">
    /// Whether the registered command line should ask the application to stay in the notification
    /// area instead of opening its main window.
    /// </param>
    void SetEnabled(bool enabled, bool startMinimized);
}
