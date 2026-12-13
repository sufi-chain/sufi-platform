using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

/// <summary>
/// A personal or shared ticket-list filter. <see cref="Query"/> is stored for a later search language and is not executed here.
/// </summary>
public class TicketSavedFilter : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid OwnerUserId { get; protected set; }

    public Guid? ProjectId { get; protected set; }

    public string Name { get; protected set; } = string.Empty;

    public bool IsShared { get; protected set; }

    public string Query { get; protected set; } = string.Empty;

    public Guid? WorkflowStatusId { get; protected set; }

    public TicketPriority? Priority { get; protected set; }

    public Guid? OrganizationUnitId { get; protected set; }

    public Guid? WorkQueueId { get; protected set; }

    public Guid? AssigneeId { get; protected set; }

    public bool NoProjectOnly { get; protected set; }

    public TicketSlaStatus? SlaStatus { get; protected set; }

    public bool UnassignedOnly { get; protected set; }

    public bool WithoutSla { get; protected set; }

    public bool RequireSlaDue { get; protected set; }

    public string? Keyword { get; protected set; }

    public string? Number { get; protected set; }

    protected TicketSavedFilter()
    {
    }

    public TicketSavedFilter(Guid id, Guid? tenantId, Guid ownerUserId, string name)
        : base(id)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        Rename(name);
    }

    public virtual bool CanRead(Guid userId) => OwnerUserId == userId || IsShared;

    public virtual bool CanChange(Guid userId) => OwnerUserId == userId;

    public virtual void Rename(string name) =>
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxSavedFilterNameLength);

    public virtual void SetSharing(bool isShared) => IsShared = isShared;

    public virtual void SetProject(Guid? projectId) =>
        ProjectId = projectId is null || projectId == Guid.Empty ? null : projectId;

    public virtual void SetQuery(string? query)
    {
        var text = string.IsNullOrWhiteSpace(query) ? string.Empty : query.Trim();
        Query = Check.Length(text, nameof(query), TicketingConsts.MaxSavedFilterQueryLength)!;
    }

    public virtual void SetCriteria(
        Guid? workflowStatusId,
        TicketPriority? priority,
        Guid? organizationUnitId,
        Guid? workQueueId,
        Guid? assigneeId,
        bool noProjectOnly,
        TicketSlaStatus? slaStatus,
        bool unassignedOnly,
        bool withoutSla,
        bool requireSlaDue,
        string? keyword,
        string? number)
    {
        WorkflowStatusId = workflowStatusId is null || workflowStatusId == Guid.Empty ? null : workflowStatusId;
        Priority = priority;
        OrganizationUnitId = organizationUnitId is null || organizationUnitId == Guid.Empty ? null : organizationUnitId;
        WorkQueueId = workQueueId is null || workQueueId == Guid.Empty ? null : workQueueId;
        AssigneeId = assigneeId is null || assigneeId == Guid.Empty ? null : assigneeId;
        NoProjectOnly = noProjectOnly;
        SlaStatus = slaStatus;
        UnassignedOnly = unassignedOnly;
        WithoutSla = withoutSla;
        RequireSlaDue = requireSlaDue;
        Keyword = Trim(keyword, TicketingConsts.MaxSavedFilterKeywordLength);
        Number = Trim(number, TicketingConsts.MaxTicketNumberLength);
    }

    private static string? Trim(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.Trim();
        return text.Length <= max ? text : text[..max];
    }
}
