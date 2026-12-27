using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

public class GetWorkQueuesInput : PagedAndSortedResultRequestDto
{
    public Guid? OrganizationUnitId { get; set; }
    public Guid? ProjectId { get; set; }
    public bool? IsActive { get; set; }
}
