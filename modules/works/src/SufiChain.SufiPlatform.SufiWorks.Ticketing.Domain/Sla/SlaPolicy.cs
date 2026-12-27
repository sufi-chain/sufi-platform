using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;

/// <summary>
/// SLA policy: first-response + resolution targets per <see cref="TicketPriority"/> on a
/// business calendar (<c>CalendarId</c>). Optional project/category scope; the most specific
/// active policy wins. <see cref="AtRiskPercent"/> (default 80) is the at-risk threshold.
/// </summary>
public class SlaPolicy : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public Guid CalendarId { get; protected set; }
    public int AtRiskPercent { get; protected set; } = 80;
    public Guid? ProjectId { get; protected set; }
    public Guid? CategoryId { get; protected set; }
    public bool IsActive { get; protected set; } = true;

    public virtual ICollection<SlaTarget> Targets { get; protected set; } = new List<SlaTarget>();

    protected SlaPolicy()
    {
    }

    public SlaPolicy(Guid id, Guid? tenantId, string name, Guid calendarId, int atRiskPercent = 80, Guid? projectId = null, Guid? categoryId = null)
        : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxSlaPolicyNameLength);
        CalendarId = calendarId;
        AtRiskPercent = atRiskPercent > 0 && atRiskPercent < 100 ? atRiskPercent : 80;
        ProjectId = projectId;
        CategoryId = categoryId;
        IsActive = true;
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxSlaPolicyNameLength);
    }

    public virtual void SetCalendar(Guid calendarId, int atRiskPercent)
    {
        CalendarId = calendarId;
        AtRiskPercent = atRiskPercent > 0 && atRiskPercent < 100 ? atRiskPercent : 80;
    }

    public virtual void SetScope(Guid? projectId, Guid? categoryId)
    {
        ProjectId = projectId;
        CategoryId = categoryId;
    }

    public virtual void SetActive(bool active)
    {
        IsActive = active;
    }

    public virtual SlaTarget SetTarget(Guid targetId, TicketPriority priority, int responseMinutes, int resolutionMinutes)
    {
        var existing = Targets.FirstOrDefault(t => t.Priority == priority);
        if (existing != null)
        {
            existing.SetDurations(responseMinutes, resolutionMinutes);
            return existing;
        }

        var target = new SlaTarget(targetId, Id, priority, responseMinutes, resolutionMinutes);
        Targets.Add(target);
        return target;
    }

    public virtual void RemoveTarget(TicketPriority priority)
    {
        var target = Targets.FirstOrDefault(t => t.Priority == priority);
        if (target != null)
        {
            Targets.Remove(target);
        }
    }

    public virtual SlaTarget? FindTarget(TicketPriority priority)
    {
        return Targets.FirstOrDefault(t => t.Priority == priority);
    }
}
