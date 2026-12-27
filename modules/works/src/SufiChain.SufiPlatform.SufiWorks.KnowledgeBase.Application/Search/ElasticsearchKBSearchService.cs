using Microsoft.Extensions.Options;
using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public class ElasticsearchKBSearchService : IKBSearchService, ITransientDependency
{
    private readonly KBSearchAppService _fallbackSearchService;
    private readonly KBSearchOptions _options;

    public ElasticsearchKBSearchService(
        KBSearchAppService fallbackSearchService,
        IOptions<KBSearchOptions> options)
    {
        _fallbackSearchService = fallbackSearchService;
        _options = options.Value;
    }

    public virtual Task<PagedResultDto<KBSearchResultDto>> SearchAsync(KBSearchInput input, CancellationToken cancellationToken = default)
    {
        return _fallbackSearchService.SearchAsync(input, cancellationToken);
    }

    public virtual Task<KBSearchResponseDto> SearchWithFacetsAsync(KBSearchInput input, CancellationToken cancellationToken = default)
    {
        return _fallbackSearchService.SearchWithFacetsAsync(input, cancellationToken);
    }

    public virtual string GetArticleIndexMappingSummary()
    {
        return $"{_options.ElasticsearchIndexName}: tenantId, projectId, articleId, categoryId, languageCode, status, visibility, title(text), slug(keyword), content(text), tags(keyword), viewCount, lastModificationTime";
    }
}
