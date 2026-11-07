namespace AvaloniaAgentWorkspace.Core.Markdown;

/// <summary>Classification of a highlighted code fragment.</summary>
public enum SyntaxTokenKind
{
    /// <summary>Everything the scanner does not classify.</summary>
    Plain,

    /// <summary>Language keyword.</summary>
    Keyword,

    /// <summary>String literal.</summary>
    String,

    /// <summary>Line or block comment.</summary>
    Comment,

    /// <summary>Numeric literal.</summary>
    Number,

    /// <summary>Type, tag or variable name.</summary>
    Type,
}
