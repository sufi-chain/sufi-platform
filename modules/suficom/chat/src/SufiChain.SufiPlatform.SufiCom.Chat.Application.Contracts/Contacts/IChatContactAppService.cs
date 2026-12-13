using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Contacts;

public interface IChatContactAppService : IApplicationService
{
    Task<PagedResultDto<ChatContactDto>> SearchAsync(SearchChatContactsInput input);
}
