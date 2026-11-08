using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Prüft, dass Bilder aus Werkzeug-Ergebnissen den Weg zum Benutzer finden statt nur im
/// Modellkontext zu verschwinden.
/// </summary>
public sealed class ToolImageCaptureTests
{
    private static readonly byte[] PngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
    ];

    [Fact]
    public async Task CaptureFilterCollectsImageContent()
    {
        var kernel = CreateKernel(new ToolImageCaptureFilter());
        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            await kernel.InvokeAsync("Probe", "capture");
        }

        var image = Assert.Single(images);
        Assert.Equal(PngBytes, image.Data);
        Assert.Equal("image/png", image.MimeType);
        Assert.Equal("image.png", image.FileName);
    }

    [Fact]
    public async Task CaptureFilterIgnoresPlainResults()
    {
        var kernel = CreateKernel(new ToolImageCaptureFilter());
        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            await kernel.InvokeAsync("Probe", "text");
        }

        Assert.Empty(images);
    }

    [Fact]
    public async Task CaptureWithoutScopeDoesNotThrow()
    {
        var kernel = CreateKernel(new ToolImageCaptureFilter());

        var result = await kernel.InvokeAsync("Probe", "capture");

        Assert.NotNull(result.GetValue<ImageContent>());
    }

    [Fact]
    public async Task CaptureFilterRunsForDirectFunctionInvocation()
    {
        // A textual tool call resolves the function first and then invokes it - the filter must
        // still see the result, otherwise the image never reaches the user.
        var kernel = CreateKernel(new ToolImageCaptureFilter());
        var function = kernel.Plugins.GetFunction("Probe", "capture");
        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            await function.InvokeAsync(kernel);
        }

        Assert.Single(images);
    }

    [Fact]
    public async Task CaptureRunsBehindAnotherFilter()
    {
        var order = new List<string>();
        var kernel = CreateKernel(new OrderFilter(order), new ToolImageCaptureFilter(), new OrderFilter(order));
        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            await kernel.InvokeAsync("Probe", "capture");
        }

        Assert.Single(images);
        Assert.Equal(["before", "before", "after", "after"], order);
    }

    [Theory]
    [InlineData("image/jpeg", "image.jpg")]
    [InlineData("image/webp", "image.webp")]
    [InlineData("application/octet-stream", "image.png")]
    public void CapturedFileNameFollowsMimeType(string mimeType, string expected)
    {
        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            Assert.True(ToolImageScope.Capture(new ImageContent(PngBytes, mimeType)));
        }

        Assert.Equal(expected, Assert.Single(images).FileName);
    }

    [Fact]
    public void CaptureReturnsFalseWithoutScope()
        => Assert.False(ToolImageScope.Capture(new ImageContent(PngBytes, "image/png")));

    [Fact]
    public void PublishAddsImageToSink()
    {
        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            Assert.True(ToolImageScope.Publish(PngBytes, "image/gif", "chart.gif"));
        }

        var image = Assert.Single(images);
        Assert.Equal(PngBytes, image.Data);
        Assert.Equal("image/gif", image.MimeType);
        Assert.Equal("chart.gif", image.FileName);
    }

    [Fact]
    public void PublishDerivesFileNameAndMimeType()
    {
        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            Assert.True(ToolImageScope.Publish(PngBytes));
        }

        var image = Assert.Single(images);
        Assert.Equal(ToolImageScope.DefaultMimeType, image.MimeType);
        Assert.Equal("image.png", image.FileName);
    }

    [Fact]
    public void PublishWithoutScopeOrDataReturnsFalse()
    {
        Assert.False(ToolImageScope.Publish(PngBytes));

        var images = new List<ToolImage>();

        using (ToolImageScope.Begin(images))
        {
            Assert.False(ToolImageScope.Publish([]));
        }

        Assert.Empty(images);
    }

    private static Kernel CreateKernel(params IFunctionInvocationFilter[] filters)
    {
        var builder = Kernel.CreateBuilder();

        foreach (var filter in filters)
        {
            builder.Services.AddSingleton(filter);
        }

        var kernel = builder.Build();
        kernel.Plugins.AddFromObject(new ProbePlugin(), "Probe");

        return kernel;
    }

    private sealed class ProbePlugin
    {
        [KernelFunction("capture")]
        [Description("Returns a picture.")]
        public ImageContent Capture() => new(PngBytes, "image/png");

        [KernelFunction("text")]
        [Description("Returns text.")]
        public string Text() => "done";
    }

    private sealed class OrderFilter(List<string> order) : IFunctionInvocationFilter
    {
        public async Task OnFunctionInvocationAsync(FunctionInvocationContext context, System.Func<FunctionInvocationContext, Task> next)
        {
            order.Add("before");
            await next(context).ConfigureAwait(false);
            order.Add("after");
        }
    }
}
