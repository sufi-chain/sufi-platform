using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;

/// <summary>
/// One block of time on a ticket. Minutes, the user who did the work, and the work date are first-class columns.
/// </summary>
public class TicketWorkLog : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid TicketId { get; protected set; }

    public Guid UserId { get; protected set; }

    public DateTime WorkDate { get; protected set; }

    public int Minutes { get; protected set; }

    public string? Note { get; protected set; }

    protected TicketWorkLog()
    {
    }

    public TicketWorkLog(
        Guid id,
        Guid? tenantId,
        Guid ticketId,
        Guid userId,
        DateTime workDate,
        int minutes,
        string? note)
        : base(id)
    {
        TenantId = tenantId;
        TicketId = ticketId;
        UserId = TicketTimeTracking.RequireUser(userId);
        WorkDate = TicketTimeTracking.NormalizeWorkDate(workDate);
        Minutes = TicketTimeTracking.RequireMinutes(minutes);
        Note = TicketTimeTracking.NormalizeNote(note);
    }

    public virtual void Revise(DateTime workDate, int minutes, string? note)
    {
        WorkDate = TicketTimeTracking.NormalizeWorkDate(workDate);
        Minutes = TicketTimeTracking.RequireMinutes(minutes);
        Note = TicketTimeTracking.NormalizeNote(note);
    }
}
