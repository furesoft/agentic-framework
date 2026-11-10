using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class ProgramControlPluginTests
{
    private static readonly WindowInfo Notepad =
        new(new nint(42), "Untitled - Notepad", "notepad");

    [Fact]
    public async Task OpenProgram_StartsTheProgramAndConfirms()
    {
        var launcher = new RecordingLauncher();
        var plugin = new ProgramControlPlugin(launcher);

        var result = await plugin.OpenProgramAsync("  notepad  ", "  ");

        Assert.Equal("notepad", launcher.LastProgram);
        Assert.Null(launcher.LastArguments);
        Assert.Contains("notepad", result);
        Assert.Contains("was started", result);
    }

    [Fact]
    public async Task OpenProgram_ForwardsArguments()
    {
        var launcher = new RecordingLauncher();
        var plugin = new ProgramControlPlugin(launcher);

        await plugin.OpenProgramAsync("notepad", " C:\\notes.txt ");

        Assert.Equal("C:\\notes.txt", launcher.LastArguments);
    }

    [Fact]
    public async Task OpenProgram_ReportsTheFailureReasonOfTheHost()
    {
        var launcher = new RecordingLauncher
        {
            Result = ProgramLaunchResult.Failure("The system cannot find the file specified."),
        };
        var plugin = new ProgramControlPlugin(launcher);

        var result = await plugin.OpenProgramAsync("doesnotexist");

        Assert.Contains("could not be started", result);
        Assert.Contains("cannot find the file", result);
    }

    [Fact]
    public async Task OpenProgram_RejectsAnEmptyProgramName()
    {
        var launcher = new RecordingLauncher();
        var plugin = new ProgramControlPlugin(launcher);

        var result = await plugin.OpenProgramAsync("   ");

        Assert.Equal("No program was named.", result);
        Assert.Null(launcher.LastProgram);
    }

    [Fact]
    public async Task OpenProgram_WithoutLauncher_ReturnsAHint()
    {
        var plugin = new ProgramControlPlugin();

        var result = await plugin.OpenProgramAsync("notepad");

        Assert.Equal("This host cannot control other programs.", result);
    }

    [Fact]
    public async Task OpenProgram_OnAnUnsupportedHost_ReturnsAHint()
    {
        var launcher = new RecordingLauncher { IsSupported = false };
        var plugin = new ProgramControlPlugin(launcher);

        var result = await plugin.OpenProgramAsync("notepad");

        Assert.Equal("This host cannot control other programs.", result);
        Assert.Null(launcher.LastProgram);
    }

    [Fact]
    public async Task WriteText_TypesIntoTheWindowMatchingTheTitle()
    {
        var input = new RecordingInput();
        var windows = new FakeWindowEnumerator([Notepad]);
        var plugin = new ProgramControlPlugin(null, input, windows);

        var result = await plugin.WriteTextToProgramAsync("hello", "notepad");

        Assert.Equal(Notepad.Handle, input.LastHandle);
        Assert.Equal("hello", input.LastText);
        Assert.False(input.LastPressEnter);
        Assert.Contains("hello".Length.ToString(), result);
        Assert.Contains("Untitled - Notepad", result);
    }

    [Fact]
    public async Task WriteText_UsesTheForegroundWindowWhenNoTitleIsGiven()
    {
        var input = new RecordingInput();
        var windows = new FakeWindowEnumerator([Notepad]) { Foreground = Notepad };
        var plugin = new ProgramControlPlugin(null, input, windows);

        await plugin.WriteTextToProgramAsync("hi");

        Assert.Equal(Notepad.Handle, input.LastHandle);
    }

    [Fact]
    public async Task WriteText_ForwardsTheEnterFlag()
    {
        var input = new RecordingInput();
        var windows = new FakeWindowEnumerator([Notepad]) { Foreground = Notepad };
        var plugin = new ProgramControlPlugin(null, input, windows);

        await plugin.WriteTextToProgramAsync("hi", pressEnter: true);

        Assert.True(input.LastPressEnter);
    }

    [Fact]
    public async Task WriteText_WithoutForegroundWindow_ExplainsTheProblem()
    {
        var input = new RecordingInput();
        var windows = new FakeWindowEnumerator([Notepad]);
        var plugin = new ProgramControlPlugin(null, input, windows);

        var result = await plugin.WriteTextToProgramAsync("hi");

        Assert.Equal("No window currently has the foreground to type into.", result);
        Assert.Null(input.LastHandle);
    }

    [Fact]
    public async Task WriteText_WithAnUnknownTitle_DoesNotType()
    {
        var input = new RecordingInput();
        var windows = new FakeWindowEnumerator([Notepad]);
        var plugin = new ProgramControlPlugin(null, input, windows);

        var result = await plugin.WriteTextToProgramAsync("hi", "calculator");

        Assert.Contains("No open window matches", result);
        Assert.Contains("calculator", result);
        Assert.Null(input.LastHandle);
    }

    [Fact]
    public async Task WriteText_ReportsTheFailureReasonOfTheHost()
    {
        var input = new RecordingInput
        {
            Result = WindowInputResult.Failure("The target window did not come to the foreground."),
        };
        var windows = new FakeWindowEnumerator([Notepad]) { Foreground = Notepad };
        var plugin = new ProgramControlPlugin(null, input, windows);

        var result = await plugin.WriteTextToProgramAsync("hi");

        Assert.Contains("could not be typed", result);
        Assert.Contains("did not come to the foreground", result);
    }

    [Fact]
    public async Task WriteText_TruncatesLongTextAndSaysSo()
    {
        var input = new RecordingInput();
        var windows = new FakeWindowEnumerator([Notepad]) { Foreground = Notepad };
        var plugin = new ProgramControlPlugin(null, input, windows);

        var text = new string('a', ProgramControlPlugin.MaxTextCharacters + 50);

        var result = await plugin.WriteTextToProgramAsync(text);

        Assert.Equal(ProgramControlPlugin.MaxTextCharacters, input.LastText!.Length);
        Assert.Contains("Only the first", result);
    }

    [Fact]
    public async Task WriteText_RejectsEmptyText()
    {
        var input = new RecordingInput();
        var windows = new FakeWindowEnumerator([Notepad]) { Foreground = Notepad };
        var plugin = new ProgramControlPlugin(null, input, windows);

        var result = await plugin.WriteTextToProgramAsync(string.Empty);

        Assert.Equal("No text was given.", result);
        Assert.Null(input.LastHandle);
    }

    [Fact]
    public async Task WriteText_WithoutInputService_ReturnsAHint()
    {
        var windows = new FakeWindowEnumerator([Notepad]) { Foreground = Notepad };
        var plugin = new ProgramControlPlugin(null, null, windows);

        var result = await plugin.WriteTextToProgramAsync("hi");

        Assert.Equal("This host cannot control other programs.", result);
    }

    [Fact]
    public void Permissions_CoverStartingProgramsAndTyping()
    {
        var plugin = new ProgramControlPlugin();

        Assert.Equal(PluginPermission.System | PluginPermission.Input, plugin.Permissions);
    }

    private sealed class RecordingLauncher : IProgramLauncher
    {
        public bool IsSupported { get; init; } = true;

        public ProgramLaunchResult Result { get; init; } = ProgramLaunchResult.Success(1234);

        public string? LastProgram { get; private set; }

        public string? LastArguments { get; private set; }

        public Task<ProgramLaunchResult> LaunchAsync(
            string program,
            string? arguments = null,
            CancellationToken cancellationToken = default)
        {
            LastProgram = program;
            LastArguments = arguments;
            return Task.FromResult(Result);
        }
    }

    private sealed class RecordingInput : IWindowInputService
    {
        public bool IsSupported => true;

        public WindowInputResult Result { get; init; } = WindowInputResult.Success();

        public nint? LastHandle { get; private set; }

        public string? LastText { get; private set; }

        public bool LastPressEnter { get; private set; }

        public Task<WindowInputResult> SendTextAsync(
            nint windowHandle,
            string text,
            bool pressEnter = false,
            CancellationToken cancellationToken = default)
        {
            LastHandle = windowHandle;
            LastText = text;
            LastPressEnter = pressEnter;
            return Task.FromResult(Result);
        }
    }

    private sealed class FakeWindowEnumerator(IReadOnlyList<WindowInfo> windows) : IWindowEnumerator
    {
        public bool IsSupported => true;

        public WindowInfo? Foreground { get; set; }

        public IReadOnlyList<WindowInfo> GetWindows() => windows;

        public WindowInfo? GetForegroundWindow() => Foreground;

        public Task<string> GetWindowTextAsync(nint handle, CancellationToken cancellationToken = default) =>
            Task.FromResult(string.Empty);
    }
}
