using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public interface IKBArticleVersionAppService : IApplicationService
{
    Task<PagedResultDto<KBArticleVersionListDto>> GetVersionsAsync(Guid articleId, PagedAndSortedResultRequestDto input);
    Task<KBArticleVersionDto> GetVersionAsync(Guid articleId, int versionNumber);
    Task<CompareVersionsDto> CompareVersionsAsync(Guid articleId, CompareKBArticleVersionsInput input);
    Task<KBArticleVersionDto> RestoreAsync(Guid articleId, int versionNumber);
}
