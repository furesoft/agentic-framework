using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

public sealed class NullInstalledProgramProvider : IInstalledProgramProvider
{
    public IReadOnlyList<InstalledProgram> GetPrograms() => [];
}
