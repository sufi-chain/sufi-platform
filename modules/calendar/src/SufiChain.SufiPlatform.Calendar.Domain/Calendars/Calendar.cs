using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp;
using Volo.Abp.MultiTenancy;
namespace SufiChain.SufiPlatform.Calendar.Calendars;

public class Calendar : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; private set; }

    public virtual string Name { get; private set; } = default!;

    public virtual CalendarKind Kind { get; private set; }

    public virtual string TimeZoneId { get; private set; } = default!;

    public virtual Guid? OwnerUserId { get; private set; }

    public virtual string? OwnerName { get; private set; }

    public virtual bool IsDefault { get; private set; }

    public virtual bool IsAlwaysOpen { get; private set; }

    public virtual string Color { get; private set; } = CalendarConsts.DefaultColor;

    public virtual List<WorkingHourRule> WorkingHourRules { get; private set; } = new();

    public virtual List<CalendarException> Exceptions { get; private set; } = new();

    public virtual List<CalendarInheritance> Inheritances { get; private set; } = new();

    protected Calendar()
    {
    }

    public Calendar(
        Guid id,
        Guid? tenantId,
        string name,
        CalendarKind kind,
        string timeZoneId,
        Guid? ownerUserId = null,
        string? ownerName = null,
        bool isDefault = false,
        bool isAlwaysOpen = false,
        string? color = null)
        : base(id)
    {
        TenantId = tenantId;
        SetName(name);
        SetKind(kind);
        SetTimeZone(timeZoneId);
        SetOwner(ownerUserId, ownerName);
        SetDefault(isDefault);
        SetAlwaysOpen(isAlwaysOpen);
        SetColor(color ?? CalendarConsts.GetDefaultColor(kind));
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), CalendarConsts.MaxNameLength);
    }

    public virtual void SetKind(CalendarKind kind)
    {
        Kind = kind;
    }

    public virtual void SetTimeZone(string timeZoneId)
    {
        Check.NotNullOrWhiteSpace(timeZoneId, nameof(timeZoneId), CalendarConsts.MaxTimeZoneIdLength);
        var zone = CalendarTimeZoneResolver.TryFind(timeZoneId);
        if (zone == null)
        {
            throw new BusinessException(CalendarErrorCodes.InvalidTimeZone);
        }

        var previous = TimeZoneId;
        if (previous == zone.Id)
        {
            return;
        }

        TimeZoneId = zone.Id;
        // Skip constructor/first-assign noise; only invalidate when an existing value changes.
        if (!string.IsNullOrEmpty(previous))
        {
            AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
        }
    }

    public virtual void SetOwner(Guid? ownerUserId, string? ownerName)
    {
        OwnerName = string.IsNullOrWhiteSpace(ownerName)
            ? null
            : Check.NotNullOrWhiteSpace(ownerName, nameof(ownerName), CalendarConsts.MaxOwnerNameLength);

        OwnerUserId = ownerUserId;
    }

    public virtual void SetDefault(bool isDefault)
    {
        IsDefault = isDefault;
    }

    public virtual void SetAlwaysOpen(bool isAlwaysOpen)
    {
        if (IsAlwaysOpen == isAlwaysOpen)
        {
            return;
        }

        IsAlwaysOpen = isAlwaysOpen;
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }

    /// <summary>
    /// Raises a cache-invalidation event (e.g. before delete) without mutating availability data.
    /// </summary>
    public virtual void NotifyChanged()
    {
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }

    public virtual void SetColor(string color)
    {
        Color = Check.NotNullOrWhiteSpace(color, nameof(color), CalendarConsts.MaxColorLength);
    }

    public virtual void ReplaceWorkingHours(IEnumerable<WorkingHourRule> rules)
    {
        var ruleList = rules.ToList();
        foreach (var dayRules in ruleList.GroupBy(x => x.DayOfWeek))
        {
            CalendarException.EnsureNoOverlaps(
                dayRules.Select(x => new WorkingHourRange(x.StartTime, x.EndTime)).ToList(),
                CalendarErrorCodes.OverlappingWorkingHours);
        }

        WorkingHourRules.Clear();
        WorkingHourRules.AddRange(ruleList);
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }

    public virtual void AddWorkingHour(WorkingHourRule rule)
    {
        ReplaceWorkingHours(WorkingHourRules.Concat(new[] { rule }));
    }

    public virtual void RemoveWorkingHour(Guid ruleId)
    {
        WorkingHourRules.RemoveAll(x => x.Id == ruleId);
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }

    public virtual void ReplaceExceptions(IEnumerable<CalendarException> exceptions)
    {
        Exceptions.Clear();
        Exceptions.AddRange(exceptions);
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }

    public virtual void AddOrReplaceException(CalendarException exception)
    {
        Exceptions.RemoveAll(x => x.Date == exception.Date);
        Exceptions.Add(exception);
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }

    public virtual void RemoveException(DateOnly date)
    {
        Exceptions.RemoveAll(x => x.Date == date);
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }

    public virtual void AddInheritance(CalendarInheritance inheritance)
    {
        Inheritances.Add(inheritance);
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }

    public virtual void RemoveInheritance(Guid parentCalendarId)
    {
        Inheritances.RemoveAll(x => x.ParentCalendarId == parentCalendarId);
        AddDistributedEvent(new SufiChain.SufiPlatform.Calendar.Events.CalendarChangedEto(Id, TenantId));
    }
}
