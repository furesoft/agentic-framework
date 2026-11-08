using System;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// The command line of the autostart entry: building it and recognising the minimized flag again.
/// Registry access is not involved, so the tests run on every platform.
/// </summary>
public sealed class AutostartCommandTests
{
    [Fact]
    public void Build_QuotesTheExecutable()
    {
        var command = AutostartCommand.Build(@"C:\Program Files\Agent\Agent.exe", startMinimized: false);

        Assert.Equal(@"""C:\Program Files\Agent\Agent.exe""", command);
    }

    [Fact]
    public void Build_AppendsMinimizedArgument()
    {
        var command = AutostartCommand.Build(@"C:\Agent\Agent.exe", startMinimized: true);

        Assert.Equal(@"""C:\Agent\Agent.exe"" --minimized", command);
        Assert.True(AutostartCommand.ContainsMinimizedArgument(command));
    }

    [Fact]
    public void Build_DoesNotDoubleQuote()
    {
        var command = AutostartCommand.Build(@"""C:\Agent\Agent.exe""", startMinimized: true);

        Assert.Equal(@"""C:\Agent\Agent.exe"" --minimized", command);
    }

    [Fact]
    public void Build_RejectsEmptyPath()
    {
        Assert.ThrowsAny<ArgumentException>(() => AutostartCommand.Build("   ", startMinimized: true));
        Assert.ThrowsAny<ArgumentException>(() => AutostartCommand.Build(null!, startMinimized: false));
    }

    [Theory]
    [InlineData("--minimized")]
    [InlineData("--MINIMIZED")]
    [InlineData("other")]
    public void IsStartMinimized_ReadsArguments(string argument)
    {
        var arguments = new[] { argument };

        Assert.Equal(
            string.Equals(argument, "--minimized", StringComparison.OrdinalIgnoreCase),
            AutostartCommand.IsStartMinimized(arguments));
    }

    [Fact]
    public void IsStartMinimized_HandlesMissingArguments()
    {
        Assert.False(AutostartCommand.IsStartMinimized([]));
        Assert.False(AutostartCommand.IsStartMinimized(null));
    }

    [Fact]
    public void ContainsMinimizedArgument_MatchesStoredValue()
    {
        Assert.True(AutostartCommand.ContainsMinimizedArgument(@"""C:\Agent\Agent.exe"" --minimized"));
        Assert.False(AutostartCommand.ContainsMinimizedArgument(@"""C:\Agent\Agent.exe"""));
        Assert.False(AutostartCommand.ContainsMinimizedArgument(null));
        Assert.False(AutostartCommand.ContainsMinimizedArgument(string.Empty));
    }

    [Fact]
    public void NullAutostartService_IsInactive()
    {
        var service = new NullAutostartService();

        Assert.False(service.IsSupported);
        Assert.False(service.IsEnabled);

        service.SetEnabled(true, startMinimized: true);

        Assert.False(service.IsEnabled);
    }
}
