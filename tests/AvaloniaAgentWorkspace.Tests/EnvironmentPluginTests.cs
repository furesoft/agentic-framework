using System;
using System.IO;
using System.Linq;
using System.Reflection;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the environment plugin: the masked listing, the direct lookup and the PATH search.
/// </summary>
public sealed class EnvironmentPluginTests
{
    private readonly EnvironmentPlugin _plugin = new();

    [Fact]
    public void Permissions_AreSystemOnly()
        => Assert.Equal(PluginPermission.System, _plugin.Permissions);

    [Fact]
    public void KernelFunctions_AreNamedAfterReadVerbs()
    {
        Assert.Equal(
            "list_environment_variables",
            typeof(EnvironmentPlugin).GetMethod(nameof(EnvironmentPlugin.ListEnvironmentVariables))!
                .GetCustomAttribute<KernelFunctionAttribute>()!.Name);
        Assert.Equal(
            "get_environment_variable",
            typeof(EnvironmentPlugin).GetMethod(nameof(EnvironmentPlugin.GetEnvironmentVariable))!
                .GetCustomAttribute<KernelFunctionAttribute>()!.Name);
        Assert.Equal(
            "find_executable",
            typeof(EnvironmentPlugin).GetMethod(nameof(EnvironmentPlugin.FindExecutable))!
                .GetCustomAttribute<KernelFunctionAttribute>()!.Name);
    }

    [Fact]
    public void ListEnvironmentVariables_FiltersByName()
    {
        var result = _plugin.ListEnvironmentVariables("PATH");

        Assert.Contains("PATH=", result);
        Assert.DoesNotContain("USERNAME=", result);
    }

    [Fact]
    public void ListEnvironmentVariables_MasksSecretLookingValues()
    {
        var name = "AGENTIC_FRAMEWORK_TEST_API_KEY";
        var previous = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, "super-secret-value");

        try
        {
            var masked = _plugin.ListEnvironmentVariables(name);
            var unmasked = _plugin.ListEnvironmentVariables(name, maskSecrets: false);
            var direct = _plugin.GetEnvironmentVariable(name);

            Assert.Contains("***", masked);
            Assert.DoesNotContain("super-secret-value", masked);
            Assert.Contains("super-secret-value", unmasked);
            Assert.Contains("super-secret-value", direct);
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, previous);
        }
    }

    [Fact]
    public void ListEnvironmentVariables_RespectsRowCap()
    {
        var result = _plugin.ListEnvironmentVariables(null, maxRows: 3);

        var rows = result
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Count(line => line.Contains('=') && !line.StartsWith('['));

        Assert.True(rows <= 3, $"expected at most 3 rows but got {rows}");
    }

    [Fact]
    public void ListEnvironmentVariables_ReportsEmptyResult()
    {
        var result = _plugin.ListEnvironmentVariables("AGENTIC_FRAMEWORK_NO_SUCH_VARIABLE_4711");

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public void GetEnvironmentVariable_ReportsMissingName()
    {
        var result = _plugin.GetEnvironmentVariable("AGENTIC_FRAMEWORK_NO_SUCH_VARIABLE_4711");

        Assert.DoesNotContain("=", result);
    }

    [Fact]
    public void GetEnvironmentVariable_RejectsEmptyName()
        => Assert.Throws<ArgumentException>(() => _plugin.GetEnvironmentVariable("  "));

    [Fact]
    public void FindExecutable_ReturnsPathEntries()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            "AvaloniaAgentWorkspace.Tests",
            "env-" + Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directory);
        var previous = Environment.GetEnvironmentVariable("PATH");

        try
        {
            var fileName = OperatingSystem.IsWindows() ? "agentic-probe.exe" : "agentic-probe";
            var executable = Path.Combine(directory, fileName);
            File.WriteAllText(executable, string.Empty);
            Environment.SetEnvironmentVariable("PATH", directory + Path.PathSeparator + previous);

            var result = _plugin.FindExecutable("agentic-probe");

            // Windows resolves PATHEXT case-insensitively, so the reported path may differ in case.
            Assert.Contains(
                Path.GetFileNameWithoutExtension(executable),
                result,
                StringComparison.OrdinalIgnoreCase);
            Assert.Contains(directory, result, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Environment.SetEnvironmentVariable("PATH", previous);
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FindExecutable_ReportsUnknownProgram()
    {
        var result = _plugin.FindExecutable("agentic-framework-no-such-program-4711");

        Assert.False(string.IsNullOrWhiteSpace(result));
    }

    [Fact]
    public void FindExecutable_RejectsEmptyName()
        => Assert.Throws<ArgumentException>(() => _plugin.FindExecutable(" "));
}
