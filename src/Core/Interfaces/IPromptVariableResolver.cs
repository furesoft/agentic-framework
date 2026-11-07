using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Replaces the runtime placeholders of a prompt (see
/// <see cref="Models.PromptVariableTokens"/>) with their current values.
/// </summary>
public interface IPromptVariableResolver
{
    /// <summary>Gets the placeholders this resolver substitutes.</summary>
    IReadOnlyList<string> Tokens { get; }

    /// <summary>
    /// Replaces every known placeholder in <paramref name="input"/>. Unknown placeholders are
    /// kept unchanged, so placeholders of the chosen prompt template survive.
    /// </summary>
    string Resolve(string input);

    /// <summary>Refreshes the values that cannot be read synchronously (the clipboard).</summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
