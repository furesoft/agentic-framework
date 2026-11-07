using Markdig;

namespace AvaloniaAgentWorkspace.Core.Markdown;

/// <summary>
/// Reduces Markdown source to the text a reader sees, so a chat message can be copied without its
/// formatting characters, code fences or table pipes.
/// </summary>
public static class MarkdownPlainTextConverter
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()
        .Build();

    /// <summary>Converts Markdown to plain text.</summary>
    /// <param name="markdown">Markdown source; may be <see langword="null"/>.</param>
    /// <returns>The rendered text, or an empty string when there is no content.</returns>
    public static string ToPlainText(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return string.Empty;
        }

        return Markdig.Markdown.ToPlainText(markdown, Pipeline).Trim();
    }
}
