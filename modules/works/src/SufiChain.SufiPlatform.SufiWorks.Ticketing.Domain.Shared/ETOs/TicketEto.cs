using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;

[Serializable]
public abstract class TicketEto : SufiIntegrationEto
{
    public Guid TicketId { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public TicketPriority Priority { get; set; }
    public Guid WorkflowStatusId { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public Guid? AssigneeId { get; set; }
    public Guid? RequesterUserId { get; set; }
}
