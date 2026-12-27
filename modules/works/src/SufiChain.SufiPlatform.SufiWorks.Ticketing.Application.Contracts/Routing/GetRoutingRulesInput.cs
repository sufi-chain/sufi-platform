using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

public class GetRoutingRulesInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// When true, returns only tenant-global rules (<see cref="RoutingRuleDto.ProjectId"/> is null).
    /// Takes precedence over <see cref="ProjectId"/>.
    /// </summary>
    public bool TenantGlobalOnly { get; set; }

    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public bool? IsActive { get; set; }
}
