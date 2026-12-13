using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public interface IKBArticleIndexingStatusAppService : IApplicationService
{
    Task<KBArticleIndexingStatusDto> GetAsync(Guid articleId);
    Task<List<KBArticleIndexingStatusDto>> GetListAsync(GetKBArticleIndexingStatusInput input);
    Task<KBArticleIndexingStatusDto> RetryAsync(Guid articleId);
}
