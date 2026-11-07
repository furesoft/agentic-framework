namespace AvaloniaAgentWorkspace.Core.Markdown;

/// <summary>Single classified fragment of a code block.</summary>
/// <param name="Kind">The classification used to pick a colour.</param>
/// <param name="Text">The verbatim fragment, including all whitespace.</param>
public sealed record SyntaxHighlightSpan(SyntaxTokenKind Kind, string Text);
