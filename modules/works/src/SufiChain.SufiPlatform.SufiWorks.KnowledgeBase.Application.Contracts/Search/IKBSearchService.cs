using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

/// <summary>
/// Human keyword/faceted KB search abstraction. This service is intentionally separate from AI RAG semantic answer generation.
/// </summary>
public interface IKBSearchService
{
    Task<PagedResultDto<KBSearchResultDto>> SearchAsync(KBSearchInput input, CancellationToken cancellationToken = default);

    Task<KBSearchResponseDto> SearchWithFacetsAsync(KBSearchInput input, CancellationToken cancellationToken = default);
}
