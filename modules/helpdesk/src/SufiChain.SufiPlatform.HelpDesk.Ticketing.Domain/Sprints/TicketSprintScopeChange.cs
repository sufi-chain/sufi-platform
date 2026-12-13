using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public class TicketSprintScopeChange : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public Guid SprintId { get; protected set; }

    public Guid TicketId { get; protected set; }

    public TicketSprintScopeChangeKind Kind { get; protected set; }

    public decimal? StoryPointsAfter { get; protected set; }

    public int? OriginalEstimateMinutesAfter { get; protected set; }

    public DateTime OccurredAt { get; protected set; }

    protected TicketSprintScopeChange()
    {
    }

    public TicketSprintScopeChange(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        Guid sprintId,
        Guid ticketId,
        TicketSprintScopeChangeKind kind,
        decimal? storyPointsAfter,
        int? originalEstimateMinutesAfter,
        DateTime occurredAt)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        SprintId = sprintId;
        TicketId = ticketId;
        Kind = kind;
        StoryPointsAfter = storyPointsAfter;
        OriginalEstimateMinutesAfter = originalEstimateMinutesAfter;
        OccurredAt = occurredAt;
    }
}
