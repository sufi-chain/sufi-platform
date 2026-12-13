using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public class TicketSprint : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public string Name { get; protected set; } = string.Empty;

    public string? Goal { get; protected set; }

    public DateTime StartOn { get; protected set; }

    public DateTime EndOn { get; protected set; }

    public TicketSprintState State { get; protected set; }

    public DateTime? StartedAt { get; protected set; }

    public DateTime? CompletedAt { get; protected set; }

    protected TicketSprint()
    {
    }

    public TicketSprint(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        string name,
        string? goal,
        DateTime startOn,
        DateTime endOn)
        : base(id)
    {
        if (projectId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.SprintProjectRequired);
        }

        TenantId = tenantId;
        ProjectId = projectId;
        State = TicketSprintState.Planned;
        ApplyDetails(name, goal, startOn, endOn, datesChange: true);
    }

    public virtual void Revise(string name, string? goal, DateTime startOn, DateTime endOn)
    {
        var datesChange = UtcDate(startOn) != StartOn || UtcDate(endOn) != EndOn;
        if (datesChange && State != TicketSprintState.Planned)
        {
            throw new BusinessException(TicketingErrorCodes.SprintDatesLocked);
        }

        ApplyDetails(name, goal, startOn, endOn, datesChange);
    }

    public virtual void Start(DateTime now)
    {
        if (State != TicketSprintState.Planned)
        {
            throw new BusinessException(TicketingErrorCodes.SprintNotPlanned);
        }

        State = TicketSprintState.Active;
        StartedAt = now;
    }

    public virtual void Complete(DateTime now)
    {
        if (State != TicketSprintState.Active)
        {
            throw new BusinessException(TicketingErrorCodes.SprintNotActive);
        }

        State = TicketSprintState.Completed;
        CompletedAt = now;
    }

    public virtual bool AcceptsScope => State != TicketSprintState.Completed;

    public static DateTime UtcDate(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
        return new DateTime(utc.Year, utc.Month, utc.Day, 0, 0, 0, DateTimeKind.Utc);
    }

    private void ApplyDetails(string name, string? goal, DateTime startOn, DateTime endOn, bool datesChange)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxSprintNameLength);
        Goal = string.IsNullOrWhiteSpace(goal)
            ? null
            : Check.Length(goal.Trim(), nameof(goal), TicketingConsts.MaxSprintGoalLength);

        if (!datesChange)
        {
            return;
        }

        var start = UtcDate(startOn);
        var end = UtcDate(endOn);
        if (end < start)
        {
            throw new BusinessException(TicketingErrorCodes.SprintDateRange);
        }

        StartOn = start;
        EndOn = end;
    }
}
