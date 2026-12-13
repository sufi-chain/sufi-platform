using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.AspNetCore.Mvc.Controllers;
using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Controllers;

[Area(KnowledgeBaseConsts.ModuleName)]
[RemoteService(Name = KnowledgeBaseConsts.ModuleName)]
[Route("api/helpdesk/kb/articles")]
public class KBArticleController : SufiControllerBase, IKBArticleAppService
{
    private readonly IKBArticleAppService _articleAppService;

    public KBArticleController(IKBArticleAppService articleAppService)
    {
        _articleAppService = articleAppService;
    }

    [HttpGet("{id:guid}")]
    public virtual Task<KBArticleDetailDto> GetAsync(Guid id, [FromQuery] string? languageCode = null) => _articleAppService.GetAsync(id, languageCode);

    [HttpGet]
    public virtual Task<PagedResultDto<KBArticleListDto>> GetListAsync(GetKBArticlesInput input) => _articleAppService.GetListAsync(input);

    [HttpGet("public")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<PagedResultDto<KBPublicArticleListDto>> GetPublicListAsync([FromQuery] GetKBArticlesInput input) => _articleAppService.GetPublicListAsync(input);

    [HttpGet("public/related")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<ListResultDto<KBPublicArticleListDto>> GetRelatedPublicAsync(
        Guid projectId,
        Guid articleId,
        Guid? categoryId,
        string languageCode) =>
        _articleAppService.GetRelatedPublicAsync(projectId, articleId, categoryId, languageCode);

    [HttpGet("public-visibility/{projectId:guid}")]
    public virtual Task<KnowledgeBasePublicVisibilitySummaryDto> GetPublicVisibilitySummaryAsync(Guid projectId) => _articleAppService.GetPublicVisibilitySummaryAsync(projectId);

    [HttpPost]
    public virtual Task<KBArticleDto> CreateAsync(CreateKBArticleDto input) => _articleAppService.CreateAsync(input);

    [HttpPut("{id:guid}")]
    public virtual Task<KBArticleDto> UpdateAsync(Guid id, UpdateKBArticleDto input) => _articleAppService.UpdateAsync(id, input);

    [HttpDelete("{id:guid}")]
    public virtual Task DeleteAsync(Guid id) => _articleAppService.DeleteAsync(id);

    [HttpPost("{id:guid}/publish")]
    public virtual Task<KBArticleDto> PublishAsync(Guid id, PublishKBArticleDto input) => _articleAppService.PublishAsync(id, input);

    [HttpPost("{id:guid}/unpublish")]
    public virtual Task<KBArticleDto> UnpublishAsync(Guid id) => _articleAppService.UnpublishAsync(id);

    [HttpPost("{id:guid}/archive")]
    public virtual Task<KBArticleDto> ArchiveAsync(Guid id) => _articleAppService.ArchiveAsync(id);

    [HttpGet("public/{projectId:guid}/{languageCode}/{slug}")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<KBPublicArticleDto> GetBySlugAsync(Guid projectId, string languageCode, string slug)
    {
        return _articleAppService.GetBySlugAsync(projectId, languageCode, slug);
    }

    [HttpGet("public/{projectId:guid}/{languageCode}/{slug}/v/{versionNumber:int}")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Search)]
    public virtual Task<KBPublicArticleDto> GetPublishedVersionAsync(Guid projectId, string languageCode, string slug, int versionNumber)
    {
        return _articleAppService.GetPublishedVersionAsync(projectId, languageCode, slug, versionNumber);
    }

    [HttpPost("{id:guid}/view-count")]
    [EnableRateLimiting(KnowledgeBasePublicRateLimitPolicies.Write)]
    public virtual Task IncrementViewCountAsync(Guid id) => _articleAppService.IncrementViewCountAsync(id);

}
