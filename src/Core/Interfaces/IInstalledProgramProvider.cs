using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>One program that the operating system reports as installed.</summary>
/// <param name="Name">Display name of the program.</param>
/// <param name="Version">Version string, when the installer recorded one.</param>
/// <param name="Publisher">Publisher/vendor, when the installer recorded one.</param>
/// <param name="InstallDate">Installation date as recorded by the installer (ISO-8601 date), if any.</param>
/// <param name="SizeBytes">Estimated size on disk in bytes, when the installer recorded one.</param>
public sealed record InstalledProgram(
    string Name,
    string? Version = null,
    string? Publisher = null,
    string? InstallDate = null,
    long? SizeBytes = null);

/// <summary>
/// Supplies the list of installed programs to the built-in installed-programs plugin. Split from the
/// plugin so tests can feed a fixed list and so hosts without the capability can substitute a
/// limited source.
/// </summary>
public interface IInstalledProgramProvider
{
    /// <summary>Gets the programs installed on this machine.</summary>
    /// <returns>The readable entries; nothing when the platform has no such catalog.</returns>
    IReadOnlyList<InstalledProgram> GetPrograms();
}
