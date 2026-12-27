using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public interface IKBSearchAppService : IApplicationService
{
    Task<PagedResultDto<KBSearchResultDto>> SearchAsync(KBSearchInput input);

    Task<KBSearchResponseDto> SearchWithFacetsAsync(KBSearchInput input);

    Task ReindexAsync(KBSearchInput input);
}
