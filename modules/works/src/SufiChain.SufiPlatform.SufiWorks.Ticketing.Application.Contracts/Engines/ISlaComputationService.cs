using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

public class SlaComputationContext
{
    public Guid TicketId { get; set; }
    public Guid? TenantId { get; set; }
    public Guid? ProjectId { get; set; }
    public Guid? CategoryId { get; set; }
    public TicketPriority Priority { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class SlaDueDates
{
    public DateTime? ResponseDueAt { get; set; }
    public DateTime? ResolutionDueAt { get; set; }
    public Guid? AppliedPolicyId { get; set; }
}

/// <summary>
/// Computes response/resolution due dates from a business calendar
/// (<c>IAvailabilityCalendarService</c>) and the SLA policy for the ticket's priority.
/// </summary>
public interface ISlaComputationService
{
    Task<SlaDueDates> ComputeDueDatesAsync(SlaComputationContext context, CancellationToken cancellationToken = default);
}
