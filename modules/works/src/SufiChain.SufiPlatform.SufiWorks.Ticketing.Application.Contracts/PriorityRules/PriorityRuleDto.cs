using SufiChain.SufiPlatform.SufiWorks.Ticketing.Priority;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;

public class PriorityRuleDto : FullAuditedEntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public PriorityRuleCondition Condition { get; set; }
    public string? MatchValue { get; set; }
    public TicketPriority ResultPriority { get; set; }
    public int Order { get; set; }
    public bool IsActive { get; set; }
    public Guid? ProjectId { get; set; }
}
