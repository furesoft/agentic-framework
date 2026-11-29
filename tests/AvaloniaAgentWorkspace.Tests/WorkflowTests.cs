using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using AvaloniaAgentWorkspace.Core.Workflows;
using Microsoft.SemanticKernel;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the workflow pipeline: prompt composition, validation, the run itself and the persisted
/// document. The kernel is faked, so nothing here needs a model provider.
/// </summary>
public sealed class WorkflowTests
{
    [Fact]
    public void Compose_ReplacesBothPlaceholders()
    {
        var prompt = WorkflowPromptComposer.Compose(
            "Fasse {previous} für {input} zusammen.",
            "Frage",
            "Antwort");

        Assert.Equal("Fasse Antwort für Frage zusammen.", prompt);
    }

    [Fact]
    public void Compose_AppendsTheInputWhenNoPlaceholderIsUsed()
    {
        var prompt = WorkflowPromptComposer.Compose("Prüfe den Text.", "Der Text", null);

        Assert.Contains("Prüfe den Text.", prompt);
        Assert.Contains("Der Text", prompt);
    }

    [Fact]
    public void Compose_AppendsThePreviousResultForLaterSteps()
    {
        var prompt = WorkflowPromptComposer.Compose("Kürze das.", "Eingabe", "Vorherige Antwort");

        Assert.Contains("Vorherige Antwort", prompt);
        Assert.DoesNotContain("Eingabe", prompt);
    }

    [Fact]
    public void Validate_AcceptsAValidWorkflow()
    {
        var workflow = CreateWorkflow();

        Assert.Empty(WorkflowValidator.Validate(workflow, ["writer", "reviewer"]));
    }

    [Fact]
    public void Validate_ReportsAMissingName()
    {
        var workflow = CreateWorkflow();
        workflow.Name = " ";

        Assert.Contains(
            WorkflowValidator.Validate(workflow, ["writer", "reviewer"]),
            issue => issue.MessageKey == "Workflows.Validation.NameMissing");
    }

    [Fact]
    public void Validate_ReportsAnEmptyWorkflow()
    {
        var workflow = new WorkflowDefinition { Name = "Leer" };

        Assert.Contains(
            WorkflowValidator.Validate(workflow),
            issue => issue.MessageKey == "Workflows.Validation.NoSteps");
    }

    [Fact]
    public void Validate_ReportsTooManySteps()
    {
        var workflow = new WorkflowDefinition { Name = "Lang" };
        for (var index = 0; index <= WorkflowValidator.MaxSteps; index++)
        {
            workflow.Steps.Add(new WorkflowStep { AgentId = "writer", Instruction = "x" });
        }

        Assert.Contains(
            WorkflowValidator.Validate(workflow),
            issue => issue.MessageKey == "Workflows.Validation.TooManySteps");
    }

    [Fact]
    public void Validate_ReportsUnknownAgentsAndMissingInstructions()
    {
        var workflow = new WorkflowDefinition
        {
            Name = "Prüfung",
            Steps =
            [
                new WorkflowStep { AgentId = "gone", Instruction = "x" },
                new WorkflowStep { AgentId = "writer", Instruction = string.Empty },
            ],
        };

        var issues = WorkflowValidator.Validate(workflow, ["writer"]);

        Assert.Contains(issues, issue => issue.MessageKey == "Workflows.Validation.AgentUnknown");
        Assert.Contains(issues, issue => issue.MessageKey == "Workflows.Validation.InstructionMissing");
    }

    [Fact]
    public async Task Run_PipesTheResultOfOneStepIntoTheNext()
    {
        var kernel = new EchoKernelService();
        var service = new WorkflowService(new MemoryAgentStore(CreateAgents()), kernel, new EchoLocalization());
        var workflow = CreateWorkflow();

        var result = await service.RunAsync(workflow, "Rohtext");

        Assert.Equal(WorkflowRunStatus.Succeeded, result.Status);
        Assert.Equal(2, result.Steps.Count);
        Assert.All(result.Steps, step => Assert.Equal(WorkflowRunStatus.Succeeded, step.Status));

        // The second prompt has to contain the finished output of the first step.
        Assert.Contains(result.Steps[0].Output!, result.Steps[1].Prompt);
        Assert.Equal(2, kernel.Calls.Count);
    }

    [Fact]
    public async Task Run_ReportsAMissingAgentAndSkipsTheRest()
    {
        var service = new WorkflowService(
            new MemoryAgentStore([CreateAgents()[0]]),
            new EchoKernelService(),
            new EchoLocalization());

            var workflow = new WorkflowDefinition
            {
                Name = "Prüfung",
                Steps =
                [
                    new WorkflowStep { AgentId = "gone", Instruction = "Schreibe" },
                    new WorkflowStep { AgentId = "writer", Instruction = "Prüfe {previous}" },
                ],
            };

            var result = await service.RunAsync(workflow, "Rohtext");

        Assert.Equal(WorkflowRunStatus.Failed, result.Status);
        Assert.Equal(WorkflowRunStatus.Failed, result.Steps[0].Status);
        Assert.Equal(WorkflowRunStatus.Skipped, result.Steps[1].Status);
            Assert.False(string.IsNullOrWhiteSpace(result.Steps[0].Error));
    }

    [Fact]
    public async Task Run_ReportsTheProgressOfEveryStep()
    {
        var service = new WorkflowService(
            new MemoryAgentStore(CreateAgents()),
            new EchoKernelService(),
            new EchoLocalization());

        var updates = new List<WorkflowStepUpdate>();
        await service.RunAsync(
            CreateWorkflow(),
            "Rohtext",
            new RecordingProgress<WorkflowStepUpdate>(updates.Add));

        Assert.Contains(updates, update => update.Step.Status == WorkflowRunStatus.Running);
        Assert.Contains(updates, update => update.Step.Status == WorkflowRunStatus.Succeeded);
    }

    [Fact]
    public void Store_RoundTripsWorkflows()
    {
        var directory = Path.Combine(Path.GetTempPath(), "workflow-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        try
        {
            var store = new JsonWorkflowStore(new FakeSettingsService(directory));
            store.Save([CreateWorkflow()]);

            var reloaded = new JsonWorkflowStore(new FakeSettingsService(directory)).Load();
            var workflow = Assert.Single(reloaded);

            Assert.Equal("Entwurf", workflow.Name);
            Assert.Equal(2, workflow.Steps.Count);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static AgentConfig[] CreateAgents() =>
    [
        new AgentConfig { Id = "writer", Name = "Autor" },
        new AgentConfig { Id = "reviewer", Name = "Lektor" },
    ];

    private static WorkflowDefinition CreateWorkflow() => new()
    {
        Name = "Entwurf",
        Steps =
        [
            new WorkflowStep { AgentId = "writer", Instruction = "Schreibe zu {input}" },
            new WorkflowStep { AgentId = "reviewer", Instruction = "Prüfe {previous}" },
        ],
    };

    private sealed class MemoryAgentStore(IReadOnlyList<AgentConfig> agents) : IAgentConfigStore
    {
        public event EventHandler? AgentsChanged;

        public string StorePath => "memory";

        public bool StoreExists => true;

        public IReadOnlyList<AgentConfig> Load() => agents;

        public void Save(IReadOnlyList<AgentConfig> agents) => throw new NotSupportedException();
    }

    private sealed class RecordingProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }

    /// <summary>Answers with the prompt it received, so chaining becomes visible.</summary>
    private sealed class EchoKernelService : ISemanticKernelService
    {
        public List<string> Calls { get; } = [];

        public IReadOnlyList<string> RegisteredPlugins => [];

        public IReadOnlyList<ToolCatalogEntry> RegisteredTools => [];

        public Task<string> SendAsync(
            IEnumerable<ChatMessageModel> history,
            AgentConfig? agent = null,
            CancellationToken cancellationToken = default,
            ToolApprovalContext? approvalContext = null,
            string? systemHint = null,
            TodoList? todoList = null,
            ICollection<ToolImage>? toolImages = null,
            Action<ToolActivity>? toolObserver = null)
        {
            var content = history.LastOrDefault()?.Content ?? string.Empty;
            Calls.Add(content);
            return Task.FromResult("ERGEBNIS(" + content + ")");
        }

        public async IAsyncEnumerable<ChatStreamFragment> StreamAsync(
            IEnumerable<ChatMessageModel> history,
            AgentConfig? agent = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default,
            ToolApprovalContext? approvalContext = null,
            string? systemHint = null,
            TodoList? todoList = null,
            ICollection<ToolImage>? toolImages = null,
            Action<ToolActivity>? toolObserver = null)
        {
            await Task.Yield();
            yield return new ChatStreamFragment(Text: "ERGEBNIS");
        }

        public Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public void ResetKernel()
        {
        }

        public void RegisterPlugin(object plugin, string? pluginName = null)
        {
        }

        public void RegisterKernelPlugin(KernelPlugin plugin)
        {
        }

        public bool UnregisterPlugin(string pluginName) => true;
    }

    private sealed class EchoLocalization : ILocalizationService
    {
        public string this[string key] => key;

        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;

        public IReadOnlyList<CultureInfo> AvailableCultures => [CultureInfo.InvariantCulture];

        public event PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler<CultureChangedEventArgs>? CultureChanged;

        public void SetCulture(string cultureName)
        {
        }

        public void SetCulture(CultureInfo culture)
        {
        }

        public string Get(string key, params object?[] arguments)
            => arguments.Length == 0
                ? key
                : string.Format(CultureInfo.InvariantCulture, key, arguments);
    }

    private sealed class FakeSettingsService(string dataDirectory) : IAppSettingsService
    {
        public AppSettings Current { get; } = new() { DataDirectory = dataDirectory };

            public string SettingsPath => Path.Combine(dataDirectory, "appsettings.user.json");

        public event EventHandler? SettingsChanged;

            public void Load()
            {
            }

        public void Save() => SettingsChanged?.Invoke(this, EventArgs.Empty);
    }
}