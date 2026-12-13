using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Services;

public interface IInboxHubConnectionAccessTokenProvider
{
    Task<string?> GetAccessTokenAsync();
}
