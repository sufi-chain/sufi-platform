using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.Calendar.Calendars;

/// <summary>
/// A user granted read-only access to one calendar. The grant does not confer edit.
/// </summary>
public class CalendarShare : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; private set; }

    public virtual Guid CalendarId { get; private set; }

    public virtual Guid UserId { get; private set; }

    protected CalendarShare()
    {
    }

    public CalendarShare(Guid id, Guid? tenantId, Guid calendarId, Guid userId)
        : base(id)
    {
        TenantId = tenantId;
        CalendarId = calendarId;
        UserId = userId;
    }
}
