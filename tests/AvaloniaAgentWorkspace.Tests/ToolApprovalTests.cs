using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Microsoft.SemanticKernel;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the approval levels of a chat session: the decision rule, the in-memory grants, the
/// selector ordering and the filter that stops a call until the user answered.
/// </summary>
public sealed class ToolApprovalTests
{
    [Theory]
    [InlineData(ToolApprovalMode.Autopilot, false, false)]
    [InlineData(ToolApprovalMode.Autopilot, true, false)]
    [InlineData(ToolApprovalMode.Manual, false, true)]
    [InlineData(ToolApprovalMode.Manual, true, true)]
    [InlineData(ToolApprovalMode.AllowForSession, false, true)]
    [InlineData(ToolApprovalMode.AllowForSession, true, false)]
    public void NeedsApproval_FollowsModeAndGrant(ToolApprovalMode mode, bool granted, bool expected)
        => Assert.Equal(expected, ToolApprovalPolicy.NeedsApproval(mode, granted));

    [Theory]
    [InlineData(ToolApprovalMode.Manual)]
    [InlineData(ToolApprovalMode.AllowForSession)]
    [InlineData(ToolApprovalMode.Autopilot)]
    public void NeedsApproval_ReadOnlyToolNeverAsks(ToolApprovalMode mode)
        => Assert.False(ToolApprovalPolicy.NeedsApproval(
            mode,
            alreadyGranted: false,
            globallyGranted: false,
            isReadOnly: true));

    [Fact]
    public void NeedsApproval_ReadOnlyFlagKeepsTheExistingRulesForWriters()
        => Assert.True(ToolApprovalPolicy.NeedsApproval(
            ToolApprovalMode.Manual,
            alreadyGranted: false,
            globallyGranted: false,
            isReadOnly: false));


    [Fact]
    public void Options_IndexMatchesEnumValue()
    {
        foreach (var mode in ToolApprovalOptions.All)
        {
            Assert.Equal((int)mode, ToolApprovalOptions.IndexOf(mode));
            Assert.Equal(mode, ToolApprovalOptions.ModeAt((int)mode));
        }
    }

    [Fact]
    public void Options_UnknownIndexFallsBackToAutopilot()
    {
        Assert.Equal(ToolApprovalMode.Autopilot, ToolApprovalOptions.ModeAt(-1));
        Assert.Equal(ToolApprovalMode.Autopilot, ToolApprovalOptions.ModeAt(99));
    }

    [Fact]
    public void Mode_RoundTripsThroughJson()
    {
        var session = new ChatSession { ToolApprovalMode = ToolApprovalMode.AllowForSession };

        var json = JsonSerializer.Serialize(session);
        var restored = JsonSerializer.Deserialize<ChatSession>(json);

        Assert.NotNull(restored);
        Assert.Equal(ToolApprovalMode.AllowForSession, restored!.ToolApprovalMode);
    }

    [Fact]
    public void Service_GrantIsScopedToSession()
    {
        var service = new ToolApprovalService();

        service.GrantForSession("a", "FileIO.read_file");

        Assert.True(service.IsGrantedForSession("a", "FileIO.read_file"));
        Assert.False(service.IsGrantedForSession("b", "FileIO.read_file"));
        Assert.False(service.IsGrantedForSession("a", "HttpPlugin.get"));
    }

    [Fact]
    public void Service_RecordsDecisionsInOrder()
    {
        var service = new ToolApprovalService();

        service.Record("a", "FileIO.read_file", "{}", ToolApprovalChoice.AllowOnce, wasAsked: true);
        service.Record("a", "FileIO.read_file", "{}", ToolApprovalChoice.Deny, wasAsked: true);

        var decisions = service.GetDecisions("a");

        Assert.Equal(2, decisions.Count);
        Assert.Equal(ToolApprovalChoice.AllowOnce, decisions[0].Choice);
        Assert.Equal(ToolApprovalChoice.Deny, decisions[1].Choice);
    }

    [Fact]
    public void Service_EmptyLogForUnknownSession()
        => Assert.Empty(new ToolApprovalService().GetDecisions("missing"));

    [Fact]
    public async Task Filter_AutopilotRunsWithoutAsking()
    {
        var prompt = new RecordingPrompt(ToolApprovalChoice.Deny);
        var filter = new ToolApprovalFunctionFilter(new ToolApprovalService(), prompt);
        bool ran;

        using (ToolApprovalScope.Begin(new ToolApprovalContext("s", ToolApprovalMode.Autopilot)))
        {
            ran = await InvokeAsync(filter);
        }

        Assert.True(ran);
        Assert.Empty(prompt.Requests);
    }

    [Fact]
    public async Task Filter_ManualAsksAndDenySkipsTheCall()
    {
        var prompt = new RecordingPrompt(ToolApprovalChoice.Deny);
        var filter = new ToolApprovalFunctionFilter(new ToolApprovalService(), prompt);
        bool ran;

        using (ToolApprovalScope.Begin(new ToolApprovalContext("s", ToolApprovalMode.Manual)))
        {
            ran = await InvokeAsync(filter);
        }

        Assert.False(ran);
        Assert.Single(prompt.Requests);
        Assert.Equal("FileIO.write_file", prompt.Requests[0].FunctionName);
    }

    [Fact]
    public async Task Filter_AllowForSessionAsksOnlyOnce()
    {
        var prompt = new RecordingPrompt(ToolApprovalChoice.AllowForSession);
        var filter = new ToolApprovalFunctionFilter(new ToolApprovalService(), prompt);

        using (ToolApprovalScope.Begin(new ToolApprovalContext("s", ToolApprovalMode.AllowForSession)))
        {
            Assert.True(await InvokeAsync(filter));
            Assert.True(await InvokeAsync(filter));
        }

        Assert.Single(prompt.Requests);
    }

    [Fact]
    public async Task Filter_WithoutScopeRunsUnasked()
    {
        var prompt = new RecordingPrompt(ToolApprovalChoice.Deny);
        var filter = new ToolApprovalFunctionFilter(new ToolApprovalService(), prompt);

        Assert.True(await InvokeAsync(filter));
        Assert.Empty(prompt.Requests);
    }

    [Fact]
    public void Service_GlobalGrantSurvivesASessionReset()
    {
        var settings = new FakeSettings();
        var service = new ToolApprovalService(settings);

        service.GrantGlobally("FileIO.read_file");
        service.Reset("s");

        Assert.True(service.IsGrantedGlobally("FileIO.read_file"));
        Assert.Contains("FileIO.read_file", settings.Current.GlobalToolApprovals);
    }

    [Fact]
    public void Service_GlobalGrantIsIdempotentAndOrdered()
    {
        var service = new ToolApprovalService(new FakeSettings());

        service.GrantGlobally("FileIO.read_file");
        service.GrantGlobally("HttpPlugin.get");
        service.GrantGlobally("FileIO.read_file");

        Assert.Equal(["FileIO.read_file", "HttpPlugin.get"], service.GetGlobalGrants());
    }

    [Fact]
    public void Service_RevokeGlobalRestoresTheQuestion()
    {
        var service = new ToolApprovalService(new FakeSettings());

        service.GrantGlobally("FileIO.read_file");
        service.RevokeGlobal("FileIO.read_file");

        Assert.False(service.IsGrantedGlobally("FileIO.read_file"));
        Assert.Empty(service.GetGlobalGrants());
    }

    [Fact]
    public void Service_GlobalGrantNeedsSettings()
    {
        var service = new ToolApprovalService();

        service.GrantGlobally("FileIO.read_file");

        Assert.False(service.IsGrantedGlobally("FileIO.read_file"));
        Assert.Empty(service.GetGlobalGrants());
    }

    [Fact]
    public async Task Filter_ReadOnlyToolRunsWithoutAskingInManualMode()
    {
        var prompt = new RecordingPrompt(ToolApprovalChoice.Deny);
        var filter = new ToolApprovalFunctionFilter(new ToolApprovalService(), prompt);
        bool ran;

        using (ToolApprovalScope.Begin(new ToolApprovalContext("s", ToolApprovalMode.Manual)))
        {
            ran = await InvokeReadAsync(filter);
        }

        Assert.True(ran);
        Assert.Empty(prompt.Requests);
    }

    [Fact]
    public async Task Filter_GlobalGrantSkipsTheQuestionInManualMode()
    {
        var prompt = new RecordingPrompt(ToolApprovalChoice.Deny);
        var service = new ToolApprovalService(new FakeSettings());
        service.GrantGlobally("FileIO.write_file");
        var filter = new ToolApprovalFunctionFilter(service, prompt);

        using (ToolApprovalScope.Begin(new ToolApprovalContext("s", ToolApprovalMode.Manual)))
        {
            Assert.True(await InvokeAsync(filter));
        }

        Assert.Empty(prompt.Requests);
    }

    [Fact]
    public async Task Filter_AlwaysChoicePersistsTheGrant()
    {
        var prompt = new RecordingPrompt(ToolApprovalChoice.AllowAlways);
        var settings = new FakeSettings();
        var service = new ToolApprovalService(settings);
        var filter = new ToolApprovalFunctionFilter(service, prompt);

        using (ToolApprovalScope.Begin(new ToolApprovalContext("s", ToolApprovalMode.Manual)))
        {
            Assert.True(await InvokeAsync(filter));
            Assert.True(await InvokeAsync(filter));
        }

        Assert.Single(prompt.Requests);
        Assert.True(service.IsGrantedGlobally("FileIO.write_file"));
        Assert.Contains("FileIO.write_file", settings.Current.GlobalToolApprovals);
    }

    /// <summary>
    /// Runs the probe function through a real kernel so the filter is invoked exactly like in
    /// production; <see cref="ProbePlugin.Runs"/> counts the calls that actually reached it.
    /// </summary>
    private static async Task<bool> InvokeAsync(ToolApprovalFunctionFilter filter)
    {
        var before = ProbePlugin.Runs;
        var builder = Kernel.CreateBuilder();
        builder.Services.AddSingleton<IFunctionInvocationFilter>(filter);
        builder.Plugins.Add(KernelPluginFactory.CreateFromType<ProbePlugin>("FileIO"));

        var kernel = builder.Build();
        await kernel.InvokeAsync("FileIO", "write_file");

        return ProbePlugin.Runs > before;
    }

    /// <summary>Same probe for a read-only function, which must never trigger a dialog.</summary>
    private static async Task<bool> InvokeReadAsync(ToolApprovalFunctionFilter filter)
    {
        var before = ReadProbePlugin.Runs;
        var builder = Kernel.CreateBuilder();
        builder.Services.AddSingleton<IFunctionInvocationFilter>(filter);
        builder.Plugins.Add(KernelPluginFactory.CreateFromType<ReadProbePlugin>("FileIO"));

        var kernel = builder.Build();
        await kernel.InvokeAsync("FileIO", "read_file");

        return ReadProbePlugin.Runs > before;
    }

    /// <summary>Minimal plugin whose only function counts how often it really ran.</summary>
    public sealed class ProbePlugin
    {
        /// <summary>Gets or sets the number of calls that reached the function.</summary>
        public static int Runs { get; set; }

        /// <summary>Counts the call and returns a fixed answer.</summary>
        /// <returns>The answer.</returns>
        [KernelFunction("write_file")]
        public string WriteFile()
        {
            Runs++;
            return "ok";
        }
    }

    /// <summary>Same idea for a function name the classifier treats as read-only.</summary>
    public sealed class ReadProbePlugin
    {
        /// <summary>Gets or sets the number of calls that reached the function.</summary>
        public static int Runs { get; set; }

        /// <summary>Counts the call and returns a fixed answer.</summary>
        /// <returns>The answer.</returns>
        [KernelFunction("read_file")]
        public string ReadFile()
        {
            Runs++;
            return "ok";
        }
    }

    private sealed class RecordingPrompt(ToolApprovalChoice answer) : IToolApprovalPrompt
    {        public List<ToolApprovalRequest> Requests { get; } = [];

        public Task<ToolApprovalChoice> AskAsync(
            ToolApprovalRequest request,
            CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return Task.FromResult(answer);
        }
    }

    /// <summary>In-memory settings that keep the permanent grants without touching the disk.</summary>
    private sealed class FakeSettings : IAppSettingsService
    {
        public AppSettings Current { get; } = new();

        public string SettingsPath => "in-memory";

        public void Load()
        {
        }

        public void Save()
        {
        }
    }
}
