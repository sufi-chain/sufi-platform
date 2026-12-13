using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Services;

public class NullInboxHubConnectionAccessTokenProvider : IInboxHubConnectionAccessTokenProvider
{
    public Task<string?> GetAccessTokenAsync()
    {
        return Task.FromResult<string?>(null);
    }
}
