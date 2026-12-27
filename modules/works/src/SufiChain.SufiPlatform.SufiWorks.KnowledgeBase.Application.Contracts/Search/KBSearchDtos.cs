using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;

public class KBSearchInput : PagedAndSortedResultRequestDto
{
    public Guid? ProjectId { get; set; }

    [StringLength(KnowledgeBaseConsts.MaxLanguageCodeLength)]
    public string? LanguageCode { get; set; }

    public Guid? CategoryId { get; set; }

    public IReadOnlyList<string> Tags { get; set; } = Array.Empty<string>();

    public ArticleStatus? Status { get; set; }

    public ArticleVisibility? Visibility { get; set; }

    public bool PublicOnly { get; set; } = true;

    public bool IncludeFacets { get; set; } = true;

    public string Query { get; set; } = string.Empty;
}

public class KBSearchResponseDto
{
    public long TotalCount { get; set; }

    public IReadOnlyList<KBSearchResultDto> Items { get; set; } = Array.Empty<KBSearchResultDto>();

    public IReadOnlyList<KBSearchFacetDto> Facets { get; set; } = Array.Empty<KBSearchFacetDto>();

    public IReadOnlyList<string> Suggestions { get; set; } = Array.Empty<string>();

    public bool ServedFromCache { get; set; }
}

public class KBSearchFacetDto
{
    public string Name { get; set; } = string.Empty;

    public IReadOnlyList<KBSearchFacetValueDto> Values { get; set; } = Array.Empty<KBSearchFacetValueDto>();
}

public class KBSearchFacetValueDto
{
    public string Value { get; set; } = string.Empty;

    public string? DisplayName { get; set; }

    public long Count { get; set; }
}
