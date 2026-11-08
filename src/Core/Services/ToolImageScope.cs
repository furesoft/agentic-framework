using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Models;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Carries the images returned by kernel functions of the running chat request to the host.
/// </summary>
/// <remarks>
/// An <see cref="AsyncLocal{T}"/> for the same reason the task list and the tool approval mode
/// travel this way: the plugins live on one shared kernel while several requests (chat, trigger,
/// Telegram) run at the same time and must not collect each other's images. Outside a request the
/// sink is empty and tool images are simply dropped.
/// </remarks>
public static class ToolImageScope
{
    /// <summary>The fallback mime type of a tool image that reports none.</summary>
    public const string DefaultMimeType = "image/png";

    private static readonly AsyncLocal<ICollection<ToolImage>?> CurrentSink = new();

    /// <summary>Gets the sink of the logical call context, or <see langword="null"/> outside a request.</summary>
    public static ICollection<ToolImage>? Current => CurrentSink.Value;

    /// <summary>
    /// Makes <paramref name="images"/> the sink of every kernel call started inside the returned
    /// scope. Nesting restores the previous sink.
    /// </summary>
    /// <param name="images">The sink of the current request, or <see langword="null"/> to disable capturing.</param>
    /// <returns>The scope that ends the registration.</returns>
    public static IDisposable Begin(ICollection<ToolImage>? images)
    {
        var previous = CurrentSink.Value;
        CurrentSink.Value = images;

        return new Scope(previous);
    }

    /// <summary>
    /// Collects the images of a kernel function result into the current sink.
    /// </summary>
    /// <param name="value">The value of <c>FunctionInvocationContext.Result</c>; anything else is ignored.</param>
    /// <returns><see langword="true"/> when at least one image was captured.</returns>
    public static bool Capture(object? value)
    {
        var sink = CurrentSink.Value;
        if (sink is null || value is null)
        {
            return false;
        }

        return Capture(value, sink);
    }

    private static bool Capture(object? value, ICollection<ToolImage> sink)
    {
        switch (value)
        {
            case ImageContent image when image.Data is { Length: > 0 } data:
                var mimeType = string.IsNullOrWhiteSpace(image.MimeType) ? DefaultMimeType : image.MimeType;
                sink.Add(new ToolImage(data.ToArray(), mimeType, SuggestFileName(mimeType)));
                return true;

            case KernelContent content when content.InnerContent is not null:
                return Capture(content.InnerContent, sink);

            case IEnumerable<KernelContent> contents:
                var captured = false;
                foreach (var content in contents)
                {
                    captured |= Capture(content, sink);
                }

                return captured;

            default:
                return false;
        }
    }

    private static string SuggestFileName(string mimeType) => mimeType switch
    {
        "image/jpeg" or "image/jpg" => "image.jpg",
        "image/gif" => "image.gif",
        "image/webp" => "image.webp",
        "image/bmp" => "image.bmp",
        _ => "image.png",
    };

    private sealed class Scope(ICollection<ToolImage>? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            CurrentSink.Value = previous;
        }
    }
}
