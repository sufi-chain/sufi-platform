using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

public interface IEmptyAssistantSessionAppService : IApplicationService
{
    Task<int> PreviewAsync();

    Task<int> CloseAsync();
}
