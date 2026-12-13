using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiForms.Enums;

namespace SufiChain.SufiPlatform.SufiForms.Jobs.Dtos;

public class GetFormDataJobsInput : PagedAndSortedResultRequestDto
{
    public string? FormKey { get; set; }
    public FormDataJobType? JobType { get; set; }
    public FormDataJobStatus? Status { get; set; }
}
