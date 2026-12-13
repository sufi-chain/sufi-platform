using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

/// <summary>
/// Default token provider for anonymous or host-unconfigured scenarios.
/// Registered only via <c>TryAddScoped</c> in the public Blazor module so hosting
/// integrations (Blazor Server/WASM) can replace it. Must NOT use
/// <see cref="ITransientDependency"/> — conventional registration would re-add this
/// after <c>Replace</c> and win as the last DI descriptor (empty access token →
/// anonymous hub → JoinOperatorsAsync denied).
/// </summary>
[DisableConventionalRegistration]
public class NullChatHubConnectionAccessTokenProvider : IChatHubConnectionAccessTokenProvider
{
    public Task<string?> GetAccessTokenAsync()
    {
        return Task.FromResult<string?>(null);
    }
}
