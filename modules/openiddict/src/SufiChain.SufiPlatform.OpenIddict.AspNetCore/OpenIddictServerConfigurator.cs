using OpenIddict.Server;

namespace SufiChain.SufiPlatform.OpenIddict;

public static class OpenIddictServerConfigurator
{
    public const string RevocationEndpoint = "connect/revocation";

    public static void ApplyEndpointsAndFlows(OpenIddictServerBuilder builder)
    {
        builder
            .SetAuthorizationEndpointUris("connect/authorize", "connect/authorize/callback")
            .SetDeviceAuthorizationEndpointUris("device")
            .SetIntrospectionEndpointUris("connect/introspect")
            .SetEndSessionEndpointUris("connect/endsession")
            .SetPushedAuthorizationEndpointUris("connect/par")
            .SetRevocationEndpointUris(RevocationEndpoint)
            .SetTokenEndpointUris("connect/token")
            .SetUserInfoEndpointUris("connect/userinfo")
            .SetEndUserVerificationEndpointUris("connect/verify");

        builder
            .AllowAuthorizationCodeFlow()
            .AllowHybridFlow()
            .AllowImplicitFlow()
            .AllowPasswordFlow()
            .AllowClientCredentialsFlow()
            .AllowRefreshTokenFlow()
            // Refresh tokens roll on each use. OpenIddict then rejects a reused
            // refresh token and revokes that token family. Leave the defaults on.
            .AllowDeviceAuthorizationFlow()
            .AllowNoneFlow()
            .AllowTokenExchangeFlow();
    }
}
