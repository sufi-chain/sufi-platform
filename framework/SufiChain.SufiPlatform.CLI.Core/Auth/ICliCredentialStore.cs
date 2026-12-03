namespace SufiChain.SufiPlatform.CLI.Auth;

public interface ICliCredentialStore
{
    CliCredential? TryRead();

    void Write(CliCredential credential);

    void Clear();
}
