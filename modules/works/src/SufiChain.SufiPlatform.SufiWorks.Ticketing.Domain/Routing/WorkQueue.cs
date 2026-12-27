using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

/// <summary>
/// A team work-queue bucket scoped by Organization Unit and optionally project/category/priority.
/// Queue contents are derived from tickets (<c>OrganizationUnitId</c> + <c>WorkQueueId</c> + unassigned),
/// so this entity is configuration, not a row-per-ticket membership.
/// </summary>
public class WorkQueue : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public Guid OrganizationUnitId { get; protected set; }
    public Guid? ProjectId { get; protected set; }
    public Guid? CategoryId { get; protected set; }
    public TicketPriority? PriorityFilter { get; protected set; }
    public bool IsActive { get; protected set; } = true;

    protected WorkQueue()
    {
    }

    public WorkQueue(
        Guid id,
        Guid? tenantId,
        string name,
        Guid organizationUnitId,
        Guid? projectId = null,
        Guid? categoryId = null,
        TicketPriority? priorityFilter = null)
        : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxWorkQueueNameLength);
        OrganizationUnitId = organizationUnitId;
        ProjectId = projectId;
        CategoryId = categoryId;
        PriorityFilter = priorityFilter;
        IsActive = true;
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxWorkQueueNameLength);
    }

    public virtual void SetScope(Guid organizationUnitId, Guid? projectId, Guid? categoryId, TicketPriority? priorityFilter)
    {
        OrganizationUnitId = organizationUnitId;
        ProjectId = projectId;
        CategoryId = categoryId;
        PriorityFilter = priorityFilter;
    }

    public virtual void SetActive(bool active)
    {
        IsActive = active;
    }
}
