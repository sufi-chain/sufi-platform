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

    /// <summary>
    /// Returns the stored credential. When the access token is inside <paramref name="refreshSkew"/>
    /// of expiry, exchanges the refresh token and stores the rotated refresh token.
    /// A credential with no recorded expiry is used as stored.
    /// </summary>
    public static async Task<CliCredential> RequireFreshAsync(
        ICliCredentialStore store,
        HttpClient http,
        TimeSpan? refreshSkew = null,
        CancellationToken cancellationToken = default)
    {
        var credential = Require(store);
        var skew = refreshSkew ?? TimeSpan.FromMinutes(1);
        var expiryKnown = credential.ExpiresAt > DateTimeOffset.UnixEpoch;
        if (!expiryKnown || credential.ExpiresAt > DateTimeOffset.UtcNow.Add(skew))
        {
            return credential;
        }

        var refreshed = await AuthorizationCodeLogin.RefreshAsync(http, credential, cancellationToken);
        store.Write(refreshed);
        return refreshed;
    }
}
