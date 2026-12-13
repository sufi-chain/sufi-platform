using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public interface IKBArticleAppService : IApplicationService
{
    Task<KBArticleDetailDto> GetAsync(Guid id, string? languageCode = null);
    Task<PagedResultDto<KBArticleListDto>> GetListAsync(GetKBArticlesInput input);
    Task<PagedResultDto<KBPublicArticleListDto>> GetPublicListAsync(GetKBArticlesInput input);
    Task<ListResultDto<KBPublicArticleListDto>> GetRelatedPublicAsync(Guid projectId, Guid articleId, Guid? categoryId, string languageCode);
    Task<KnowledgeBasePublicVisibilitySummaryDto> GetPublicVisibilitySummaryAsync(Guid projectId);
    Task<KBArticleDto> CreateAsync(CreateKBArticleDto input);
    Task<KBArticleDto> UpdateAsync(Guid id, UpdateKBArticleDto input);
    Task DeleteAsync(Guid id);
    Task<KBArticleDto> PublishAsync(Guid id, PublishKBArticleDto input);
    Task<KBArticleDto> UnpublishAsync(Guid id);
    Task<KBArticleDto> ArchiveAsync(Guid id);
    Task<KBPublicArticleDto> GetBySlugAsync(Guid projectId, string languageCode, string slug);
    Task<KBPublicArticleDto> GetPublishedVersionAsync(Guid projectId, string languageCode, string slug, int versionNumber);
    Task IncrementViewCountAsync(Guid id);
}
