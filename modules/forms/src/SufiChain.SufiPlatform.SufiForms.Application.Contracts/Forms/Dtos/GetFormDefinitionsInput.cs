using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Forms.Dtos;

public class GetFormDefinitionsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public FormPublishState? PublishState { get; set; }
    public bool? IsActive { get; set; }
}
