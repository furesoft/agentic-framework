using System;
using System.Collections.Generic;
using System.Threading;
using ColorCode;
using ColorCode.Common;
using ColorCode.Compilation;
using ColorCode.Parsing;

namespace AvaloniaAgentWorkspace.Core.Markdown;

/// <summary>
/// Splits a fenced code block into token spans the renderer can colour. Tokenising is delegated to
/// ColorCode; this type maps its scope names onto <see cref="SyntaxTokenKind"/> and keeps the
/// result free of any UI or colour decision. Blocks whose language is unknown stay a single
/// <see cref="SyntaxTokenKind.Plain"/> span so the text is never lost.
/// </summary>
public static class SyntaxHighlighter
{
    private static readonly object Gate = new();

    private static readonly LanguageRepository Repository = CreateRepository();

    private static readonly LanguageParser Parser = new(
        new LanguageCompiler(new Dictionary<string, CompiledLanguage>(), new ReaderWriterLockSlim()),
        Repository);

    /// <summary>Maps a ColorCode scope name onto a token kind; unmapped scopes stay plain.</summary>
    private static readonly Dictionary<string, SyntaxTokenKind> ScopeKinds = new(StringComparer.Ordinal)
    {
        [ScopeName.Keyword] = SyntaxTokenKind.Keyword,
        [ScopeName.ControlKeyword] = SyntaxTokenKind.Keyword,
        [ScopeName.PreprocessorKeyword] = SyntaxTokenKind.Keyword,
        [ScopeName.PseudoKeyword] = SyntaxTokenKind.Keyword,

        [ScopeName.String] = SyntaxTokenKind.String,
        [ScopeName.StringEscape] = SyntaxTokenKind.String,
        [ScopeName.StringCSharpVerbatim] = SyntaxTokenKind.String,
        [ScopeName.JsonString] = SyntaxTokenKind.String,
        [ScopeName.JsonKey] = SyntaxTokenKind.String,
        [ScopeName.HtmlAttributeValue] = SyntaxTokenKind.String,
        [ScopeName.HtmlEntity] = SyntaxTokenKind.String,
        [ScopeName.XmlAttributeValue] = SyntaxTokenKind.String,
        [ScopeName.XmlAttributeQuotes] = SyntaxTokenKind.String,
        [ScopeName.XmlCDataSection] = SyntaxTokenKind.String,

        [ScopeName.Comment] = SyntaxTokenKind.Comment,
        [ScopeName.HtmlComment] = SyntaxTokenKind.Comment,
        [ScopeName.XmlComment] = SyntaxTokenKind.Comment,
        [ScopeName.XmlDocComment] = SyntaxTokenKind.Comment,
        [ScopeName.XmlDocTag] = SyntaxTokenKind.Comment,

        [ScopeName.Number] = SyntaxTokenKind.Number,
        [ScopeName.JsonNumber] = SyntaxTokenKind.Number,

        [ScopeName.ClassName] = SyntaxTokenKind.Type,
        [ScopeName.Type] = SyntaxTokenKind.Type,
        [ScopeName.TypeVariable] = SyntaxTokenKind.Type,
        [ScopeName.NameSpace] = SyntaxTokenKind.Type,
        [ScopeName.Attribute] = SyntaxTokenKind.Type,
        [ScopeName.HtmlElementName] = SyntaxTokenKind.Type,
        [ScopeName.HtmlAttributeName] = SyntaxTokenKind.Type,
        [ScopeName.XmlName] = SyntaxTokenKind.Type,
        [ScopeName.XmlAttribute] = SyntaxTokenKind.Type,
        [ScopeName.PowerShellType] = SyntaxTokenKind.Type,
    };

    /// <summary>
    /// Maps the shorthands used in fenced info strings onto the identifiers ColorCode understands.
    /// Languages without an entry and unknown identifiers render as plain text.
    /// </summary>
    private static readonly Dictionary<string, string> LanguageAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cs"] = "csharp",
        ["c#"] = "csharp",
        ["csharp"] = "csharp",
        ["js"] = "javascript",
        ["javascript"] = "javascript",
        ["ts"] = "typescript",
        ["typescript"] = "typescript",
        ["py"] = "python",
        ["python"] = "python",
        ["c++"] = "cpp",
        ["cpp"] = "cpp",
        ["vb"] = "vbnet",
        ["vbnet"] = "vbnet",
        ["vb.net"] = "vbnet",
        ["fs"] = "fsharp",
        ["fsharp"] = "fsharp",
        ["ps1"] = "powershell",
        ["pwsh"] = "powershell",
        ["powershell"] = "powershell",
        ["htm"] = "html",
        ["html"] = "html",
        ["md"] = "markdown",
        ["markdown"] = "markdown",
        ["xaml"] = "xml",
        ["axaml"] = "xml",
        ["csproj"] = "xml",
        ["svg"] = "xml",
        ["xml"] = "xml",
        ["sql"] = "sql",
        ["java"] = "java",
        ["css"] = "css",
        ["php"] = "php",
    };

    /// <summary>Highlights a code block.</summary>
    /// <param name="code">The verbatim code content.</param>
    /// <param name="languageId">Language identifier taken from the fence info string; may be empty.</param>
    /// <returns>The token spans in document order; one plain span when nothing could be highlighted.</returns>
    public static IReadOnlyList<SyntaxHighlightSpan> Highlight(string? code, string? languageId)
    {
        if (string.IsNullOrEmpty(code))
        {
            return Array.Empty<SyntaxHighlightSpan>();
        }

        var language = ResolveLanguage(languageId);
        if (language is null)
        {
            return new SyntaxHighlightSpan[] { new(SyntaxTokenKind.Plain, code) };
        }

        var spans = new List<SyntaxHighlightSpan>();

        try
        {
            lock (Gate)
            {
                Parser.Parse(code, language, (parsed, scopes) => Collect(parsed, scopes, spans));
            }
        }
        catch (ArgumentException)
        {
            // A language the parser cannot handle must not break rendering of the answer.
            return new SyntaxHighlightSpan[] { new(SyntaxTokenKind.Plain, code) };
        }

        return spans.Count == 0 ? new SyntaxHighlightSpan[] { new(SyntaxTokenKind.Plain, code) } : spans;
    }

    private static void Collect(string parsed, IList<Scope> scopes, List<SyntaxHighlightSpan> spans)
    {
        var ordered = new List<Scope>(scopes);
        ordered.Sort((left, right) => left.Index.CompareTo(right.Index));

        var position = 0;

        foreach (var scope in ordered)
        {
            if (scope.Index < position || scope.Index >= parsed.Length)
            {
                continue;
            }

            if (scope.Index > position)
            {
                AddSpan(spans, SyntaxTokenKind.Plain, parsed.Substring(position, scope.Index - position));
            }

            var length = Math.Min(scope.Length, parsed.Length - scope.Index);
            AddSpan(spans, ResolveKind(scope.Name), parsed.Substring(scope.Index, length));
            position = scope.Index + length;
        }

        if (position < parsed.Length)
        {
            AddSpan(spans, SyntaxTokenKind.Plain, parsed.Substring(position));
        }
    }

    private static void AddSpan(List<SyntaxHighlightSpan> spans, SyntaxTokenKind kind, string text)
    {
        if (text.Length == 0)
        {
            return;
        }

        if (spans.Count > 0 && spans[^1].Kind == kind)
        {
            spans[^1] = spans[^1] with { Text = spans[^1].Text + text };
            return;
        }

        spans.Add(new SyntaxHighlightSpan(kind, text));
    }

    private static SyntaxTokenKind ResolveKind(string? scopeName)
        => scopeName is not null && ScopeKinds.TryGetValue(scopeName, out var kind)
            ? kind
            : SyntaxTokenKind.Plain;

    private static ILanguage? ResolveLanguage(string? languageId)
    {
        if (string.IsNullOrWhiteSpace(languageId))
        {
            return null;
        }

        var normalized = languageId.Trim();
        if (!LanguageAliases.TryGetValue(normalized, out var identifier))
        {
            return null;
        }

        try
        {
            return Languages.FindById(identifier);
        }
        catch (Exception exception) when (exception is ArgumentException or KeyNotFoundException)
        {
            return null;
        }
    }

    private static LanguageRepository CreateRepository()
    {
        var repository = new LanguageRepository(new Dictionary<string, ILanguage>());

        foreach (var language in Languages.All)
        {
            repository.Load(language);
        }

        return repository;
    }
}
