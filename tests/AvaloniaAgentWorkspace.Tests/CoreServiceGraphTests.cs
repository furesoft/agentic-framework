using System;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.DependencyInjection;
using AvaloniaAgentWorkspace.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Guards the service graph: resolving the singleton chain the shell needs at start-up must finish
/// instead of deadlocking. A cycle between singleton factories does not throw in Microsoft DI; it
/// blocks the calling thread forever, which is exactly what this test makes visible.
/// </summary>
public sealed class CoreServiceGraphTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Container_ResolvesTheStartupChainWithoutHanging()
    {
        await using var provider = BuildProvider();

        var resolution = Task.Run(() =>
        {
            provider.GetRequiredService<ISemanticKernelService>();
            provider.GetRequiredService<IRagService>();
            provider.GetRequiredService<IWorkflowService>();
            provider.GetRequiredService<IWorkflowStore>();
        });

        var finished = await Task.WhenAny(resolution, Task.Delay(Limit));

        Assert.Same(resolution, finished);
        await resolution;
    }

    [Fact]
    public async Task Container_ResolvesTheWorkflowServiceWithoutBuildingAPipeline()
    {
        await using var provider = BuildProvider();

        var resolution = Task.Run(() => provider.GetRequiredService<IWorkflowService>());
        var finished = await Task.WhenAny(resolution, Task.Delay(Limit));

        Assert.Same(resolution, finished);
        Assert.NotNull(await resolution);
    }

    /// <summary>
    /// Builds the core container the way the application does, with a silent logger. Logging is
    /// required because some services take an <c>ILogger&lt;T&gt;</c> as a mandatory dependency.
    /// </summary>
    /// <returns>The provider under test.</returns>
    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddCoreServices();

        return services.BuildServiceProvider();
    }
}
