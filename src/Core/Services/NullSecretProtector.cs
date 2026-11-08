using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// Secret protector for hosts without a platform encryption API.
/// </summary>
/// <remarks>
/// It deliberately stores nothing: <see cref="Protect"/> returns <see langword="null"/>, so the
/// caller keeps the secret in memory for the current run and writes an empty field, instead of
/// silently writing the token as readable text.
/// </remarks>
public sealed class NullSecretProtector : ISecretProtector
{
    /// <inheritdoc />
    public bool IsAvailable => false;

    /// <inheritdoc />
    public string? Protect(string plaintext) => null;

    /// <inheritdoc />
    public string? Unprotect(string protectedValue) => null;
}
