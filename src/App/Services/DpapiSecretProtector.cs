using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using AvaloniaAgentWorkspace.Core.Interfaces;

namespace AvaloniaAgentWorkspace.App.Services;

/// <summary>
/// Encrypts secrets with the Windows data protection API (DPAPI), bound to the current user.
/// </summary>
/// <remarks>
/// The settings file sits in the roaming profile and is therefore copied by backup tools and sync
/// clients. DPAPI keeps the ciphertext tied to the Windows account, so a copied file is worthless on
/// another machine or for another user, and the application needs no key management of its own.
/// Only the host knows the platform, which is why this lives here and the core only sees
/// <see cref="ISecretProtector"/>.
/// </remarks>
public sealed class DpapiSecretProtector : ISecretProtector
{
    private const int CryptProtectUiForbidden = 0x1;

    /// <inheritdoc />
    public bool IsAvailable => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public string? Protect(string plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);

        if (!IsAvailable)
        {
            return null;
        }

        try
        {
            var data = Encoding.UTF8.GetBytes(plaintext);
            return Convert.ToBase64String(Transform(data, protect: true));
        }
        catch (Exception ex) when (ex is CryptographicException or DllNotFoundException or EntryPointNotFoundException)
        {
            // No protection means "store nothing": the token then lives in memory for this run only.
            return null;
        }
    }

    /// <inheritdoc />
    public string? Unprotect(string protectedValue)
    {
        ArgumentNullException.ThrowIfNull(protectedValue);

        if (!IsAvailable)
        {
            return null;
        }

        try
        {
            var data = Convert.FromBase64String(protectedValue);
            return Encoding.UTF8.GetString(Transform(data, protect: false));
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or DllNotFoundException or EntryPointNotFoundException)
        {
            // A value written on another machine cannot be read here; the caller falls back to "no secret".
            return null;
        }
    }

    private static byte[] Transform(byte[] data, bool protect)
    {
        var input = new DataBlob();
        var output = new DataBlob();

        try
        {
            input.Data = Marshal.AllocHGlobal(data.Length);
            input.Size = data.Length;
            Marshal.Copy(data, 0, input.Data, data.Length);

            var description = protect ? "AvaloniaAgentWorkspace" : null;
            var success = protect
                ? CryptProtectData(ref input, description, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, ref output)
                : CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, ref output);

            if (!success)
            {
                throw new CryptographicException(Marshal.GetLastWin32Error());
            }

            var result = new byte[output.Size];
            Marshal.Copy(output.Data, result, 0, output.Size);
            return result;
        }
        finally
        {
            if (input.Data != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(input.Data);
            }

            if (output.Data != IntPtr.Zero)
            {
                LocalFree(output.Data);
            }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int Size;
        public IntPtr Data;
    }

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptProtectData(
        ref DataBlob dataIn,
        string? description,
        IntPtr entropy,
        IntPtr reserved,
        IntPtr prompt,
        int flags,
        ref DataBlob dataOut);

    [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptUnprotectData(
        ref DataBlob dataIn,
        IntPtr description,
        IntPtr entropy,
        IntPtr reserved,
        IntPtr prompt,
        int flags,
        ref DataBlob dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr handle);
}
