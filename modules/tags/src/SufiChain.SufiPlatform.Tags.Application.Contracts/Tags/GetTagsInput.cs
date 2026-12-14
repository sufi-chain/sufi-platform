using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.Tags.Tags;

public class GetTagsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }

    public string? Scope { get; set; }
}
