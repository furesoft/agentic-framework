namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Encrypts a small secret before it is written to the settings file.
/// </summary>
/// <remarks>
/// The settings file lives in the user's roaming profile and is copied by backup tools, so a bot
/// token must not be stored as readable text. The core only knows the abstraction: the encryption
/// itself is platform specific and lives in the host, which is why a host without an implementation
/// keeps the secret in memory only (see <see cref="Services.NullSecretProtector"/>).
/// </remarks>
public interface ISecretProtector
{
    /// <summary>Gets a value indicating whether secrets can be persisted on this machine.</summary>
    bool IsAvailable { get; }

    /// <summary>Encrypts a secret for storage.</summary>
    /// <param name="plaintext">The secret.</param>
    /// <returns>The encoded protected value, or <see langword="null"/> when protection is unavailable.</returns>
    string? Protect(string plaintext);

    /// <summary>Decrypts a stored secret.</summary>
    /// <param name="protectedValue">The stored value.</param>
    /// <returns>The secret, or <see langword="null"/> when the value cannot be decrypted.</returns>
    string? Unprotect(string protectedValue);
}
