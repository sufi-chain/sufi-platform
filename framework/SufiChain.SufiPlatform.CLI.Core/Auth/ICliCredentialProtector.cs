namespace SufiChain.SufiPlatform.CLI.Auth;

public interface ICliCredentialProtector
{
    bool IsProtected(ReadOnlySpan<byte> payload);

    byte[] Protect(byte[] plaintext);

    byte[] Unprotect(byte[] payload);
}
