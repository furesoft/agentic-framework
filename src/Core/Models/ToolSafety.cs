using System;
using System.Collections.Generic;
using System.Text;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Classifies a tool by its name to decide whether it only reads or changes something.
/// </summary>
/// <remarks>
/// Semantic Kernel offers no metadata for this: neither <c>[KernelFunction]</c> nor the MCP
/// descriptor surface a write flag, and plugins from a NuGet package cannot be changed. The name
/// is therefore the only signal that is available for every tool, including MCP ones.
/// <para>
/// The rule is deliberately asymmetric: a call only counts as read-only when the name contains a
/// read verb (like <c>get</c>, <c>list</c> or <c>read</c>) <em>and</em> no write verb (like
/// <c>write</c>, <c>delete</c> or <c>send</c>). Unknown names - a tool called <c>frobnicate</c>,
/// for example - are treated as changing, so the user is still asked.
/// </para>
/// </remarks>
public static class ToolSafety
{
    /// <summary>
    /// Tokens that mark a function as reading only.
    /// </summary>
    private static readonly HashSet<string> ReadTokens = new(StringComparer.Ordinal)
    {
        "calculate",
        "check",
        "compute",
        "count",
        "describe",
        "diff",
        "dump",
        "exists",
        "fetch",
        "find",
        "get",
        "history",
        "info",
        "inspect",
        "list",
        "log",
        "look",
        "lookup",
        "peek",
        "preview",
        "probe",
        "query",
        "read",
        "recall",
        "scan",
        "scrape",
        "screenshot",
        "search",
        "show",
        "snapshot",
        "stat",
        "stats",
        "status",
        "view",
    };

    /// <summary>
    /// Tokens that mark a function as changing something. They win over every read token, so
    /// <c>read_and_delete</c> still asks.
    /// </summary>
    private static readonly HashSet<string> WriteTokens = new(StringComparer.Ordinal)
    {
        "add",
        "append",
        "apply",
        "applypatch",
        "ask",
        "call",
        "cancel",
        "clear",
        "click",
        "close",
        "commit",
        "copy",
        "create",
        "delete",
        "disable",
        "download",
        "edit",
        "enable",
        "eval",
        "evaluate",
        "exec",
        "execute",
        "forget",
        "focus",
        "handle",
        "insert",
        "install",
        "invoke",
        "kill",
        "launch",
        "lock",
        "maximize",
        "merge",
        "minimize",
        "move",
        "notify",
        "open",
        "paste",
        "patch",
        "post",
        "prepend",
        "press",
        "pull",
        "push",
        "put",
        "remember",
        "remove",
        "rename",
        "replace",
        "reset",
        "restart",
        "revert",
        "run",
        "save",
        "schedule",
        "send",
        "set",
        "start",
        "stop",
        "toggle",
        "type",
        "uninstall",
        "unlock",
        "update",
        "upload",
        "write",
    };

    /// <summary>
    /// Answers whether a tool only reads and may therefore run without asking the user.
    /// </summary>
    /// <param name="functionName">
    /// Plugin-qualified name (<c>Plugin.Funktion</c>) or a bare function name; the plugin part is
    /// ignored so a plugin called <c>Web</c> cannot make a call look like a read.
    /// </param>
    /// <returns><see langword="true"/> for a name that reads and does not change anything.</returns>
    public static bool IsReadOnly(string? functionName)
    {
        if (string.IsNullOrWhiteSpace(functionName))
        {
            return false;
        }

        var tokens = Tokenize(StripPlugin(functionName));

        if (tokens.Count == 0)
        {
            return false;
        }

        var reads = false;

        foreach (var token in tokens)
        {
            if (WriteTokens.Contains(token))
            {
                return false;
            }

            reads |= ReadTokens.Contains(token);
        }

        return reads;
    }

    /// <summary>Removes a leading plugin qualifier, keeping the function part.</summary>
    private static string StripPlugin(string functionName)
    {
        var separator = functionName.LastIndexOf('.');

        return separator >= 0 && separator < functionName.Length - 1
            ? functionName[(separator + 1)..]
            : functionName;
    }

    /// <summary>
    /// Splits a name into lowercase words across separators (<c>_</c>, <c>-</c>, <c>.</c>) and
    /// camel humps, so <c>GetWindowText</c> and <c>get_window_text</c> yield the same tokens.
    /// </summary>
    private static List<string> Tokenize(string name)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();

        for (var i = 0; i < name.Length; i++)
        {
            var character = name[i];

            if (!char.IsLetterOrDigit(character))
            {
                Flush(tokens, current);
                continue;
            }

            var startsHump = char.IsUpper(character)
                && current.Length > 0
                && (char.IsLower(current[current.Length - 1])
                    || (i + 1 < name.Length && char.IsLower(name[i + 1])));

            if (startsHump)
            {
                Flush(tokens, current);
            }

            current.Append(char.ToLowerInvariant(character));
        }

        Flush(tokens, current);
        return tokens;
    }

    private static void Flush(List<string> tokens, StringBuilder current)
    {
        if (current.Length == 0)
        {
            return;
        }

        tokens.Add(current.ToString());
        current.Clear();
    }
}
