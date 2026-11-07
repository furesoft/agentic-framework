using System;
using System.Reflection;
using System.Text.RegularExpressions;
using AvaloniaAgentWorkspace.Core.Models;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Guards the versioning pipeline configured in <c>GitVersion.yml</c> and
/// <c>Directory.Build.props</c>: every assembly must expose the SemVer computed by
/// GitVersion, and all assemblies of the solution must share that version.
/// </summary>
public sealed class AssemblyVersionTests
{
    private static readonly Regex SemanticVersionPattern = new(
        @"^\d+\.\d+\.\d+([-+][0-9A-Za-z.\-+]+)?$",
        RegexOptions.CultureInvariant);

    [Fact]
    public void InformationalVersion_IsSemanticVersion()
    {
        var informationalVersion = GetInformationalVersion(typeof(AgentConfig).Assembly);

        Assert.False(string.IsNullOrWhiteSpace(informationalVersion));
        Assert.Matches(SemanticVersionPattern, informationalVersion);
    }

    [Fact]
    public void InformationalVersion_IsNotSdkDefault()
    {
        // Without GitVersion the SDK stamps "1.0.0"; a missing/ignored configuration
        // would therefore silently pass a pure SemVer check.
        var informationalVersion = GetInformationalVersion(typeof(AgentConfig).Assembly);

        Assert.NotEqual("1.0.0", informationalVersion);
    }

    [Fact]
    public void AssemblyVersion_MatchesInformationalVersion()
    {
        var assembly = typeof(AgentConfig).Assembly;
        var assemblyVersion = assembly.GetName().Version;

        Assert.NotNull(assemblyVersion);

        var informationalVersion = GetInformationalVersion(assembly);
        var expected = $"{assemblyVersion!.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}";

        Assert.StartsWith(expected, informationalVersion, StringComparison.Ordinal);
    }

    [Fact]
    public void AllAssemblies_ShareTheSameVersion()
    {
        var coreVersion = GetInformationalVersion(typeof(AgentConfig).Assembly);
        var testVersion = GetInformationalVersion(typeof(AssemblyVersionTests).Assembly);

        Assert.Equal(coreVersion, testVersion);
    }

    private static string GetInformationalVersion(Assembly assembly)
    {
        var attribute = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();

        Assert.NotNull(attribute);

        return attribute!.InformationalVersion;
    }
}
