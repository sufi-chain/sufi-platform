namespace SufiChain.SufiPlatform.CLI.Auth;

/// <summary>
/// Leaves the credential JSON unchanged. Used on Linux and macOS, where the store
/// relies on file mode 0600 (owner read and write only) instead of DPAPI.
/// </summary>
public sealed class PlaintextCredentialProtector : ICliCredentialProtector
{
    public bool IsProtected(ReadOnlySpan<byte> payload) => false;

    public byte[] Protect(byte[] plaintext) => plaintext;

    public byte[] Unprotect(byte[] payload) => payload;
}
