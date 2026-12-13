using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.AiUsage;

public interface IChatAssistantAvailabilityAppService : IApplicationService
{
    Task<ChatAssistantAvailabilityDto> GetAsync();
}
