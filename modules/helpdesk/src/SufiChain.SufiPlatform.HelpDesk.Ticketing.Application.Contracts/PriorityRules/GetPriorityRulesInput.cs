using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Priority;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.PriorityRules;

public class GetPriorityRulesInput : PagedAndSortedResultRequestDto
{
    /// <summary>
    /// When true, returns only tenant-global rules (<see cref="PriorityRuleDto.ProjectId"/> is null).
    /// Takes precedence over <see cref="ProjectId"/>.
    /// </summary>
    public bool TenantGlobalOnly { get; set; }

    public PriorityRuleCondition? Condition { get; set; }
    public TicketPriority? ResultPriority { get; set; }
    public bool? IsActive { get; set; }
    public Guid? ProjectId { get; set; }
}
