using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

public class UpdateWorkQueueDto
{
    [Required]
    [StringLength(TicketingConsts.MaxWorkQueueNameLength)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public Guid OrganizationUnitId { get; set; }

    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public TicketPriority? PriorityFilter { get; set; }
    public bool IsActive { get; set; } = true;
}
