using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Priority;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;

public class UpdatePriorityRuleDto
{
    [Required]
    [StringLength(TicketingConsts.MaxPriorityRuleNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public PriorityRuleCondition Condition { get; set; }

    public string? MatchValue { get; set; }

    [Required]
    public TicketPriority ResultPriority { get; set; } = TicketPriority.Normal;

    public int Order { get; set; }

    public bool IsActive { get; set; } = true;

    public Guid? ProjectId { get; set; }
}
