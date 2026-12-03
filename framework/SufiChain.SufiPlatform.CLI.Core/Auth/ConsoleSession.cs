namespace SufiChain.SufiPlatform.CLI.Auth;

public static class ConsoleSession
{
    public static CliCredential Require(ICliCredentialStore store)
    {
        var credential = store.TryRead();
        if (credential is null || string.IsNullOrWhiteSpace(credential.AccessToken))
        {
            throw new CliLoginRequiredException();
        }

        return credential;
    }
}
