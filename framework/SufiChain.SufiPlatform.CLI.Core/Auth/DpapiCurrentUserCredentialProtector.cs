using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace SufiChain.SufiPlatform.CLI.Auth;

/// <summary>
/// DPAPI protection for the current Windows user. The blob cannot be read by another user
/// or on another machine.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class DpapiCurrentUserCredentialProtector : ICliCredentialProtector
{
    internal static ReadOnlySpan<byte> Prefix => "SUFIENC1"u8;

    public bool IsProtected(ReadOnlySpan<byte> payload) => payload.StartsWith(Prefix);

    public byte[] Protect(byte[] plaintext)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var protectedBytes = ProtectedData.Protect(plaintext, optionalEntropy: null, DataProtectionScope.CurrentUser);
        var payload = new byte[Prefix.Length + protectedBytes.Length];
        Prefix.CopyTo(payload);
        protectedBytes.CopyTo(payload, Prefix.Length);
        return payload;
    }

    public byte[] Unprotect(byte[] payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (!IsProtected(payload))
        {
            throw new InvalidOperationException("The credential file is not a DPAPI payload.");
        }

        var protectedBytes = payload.AsSpan(Prefix.Length).ToArray();
        try
        {
            return ProtectedData.Unprotect(protectedBytes, optionalEntropy: null, DataProtectionScope.CurrentUser);
        }
        finally
        {
            Array.Clear(protectedBytes);
        }
    }
}
