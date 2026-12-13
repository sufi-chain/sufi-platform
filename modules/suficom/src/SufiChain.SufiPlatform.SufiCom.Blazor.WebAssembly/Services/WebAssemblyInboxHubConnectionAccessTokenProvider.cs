using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using SufiChain.SufiPlatform.SufiCom.Blazor.Services;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.WebAssembly.Services;

public class WebAssemblyInboxHubConnectionAccessTokenProvider : IInboxHubConnectionAccessTokenProvider
{
    protected IAccessTokenProvider AccessTokenProvider { get; }

    public WebAssemblyInboxHubConnectionAccessTokenProvider(IAccessTokenProvider accessTokenProvider)
    {
        AccessTokenProvider = accessTokenProvider;
    }

    public virtual async Task<string?> GetAccessTokenAsync()
    {
        var result = await AccessTokenProvider.RequestAccessToken();
        return result.TryGetToken(out var token) ? token.Value : null;
    }
}
