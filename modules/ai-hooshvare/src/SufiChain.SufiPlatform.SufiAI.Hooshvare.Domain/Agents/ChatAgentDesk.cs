using SufiChain.SufiPlatform.SufiAI.Hooshvare;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// A user-created agent. Name and standing instructions are dedicated fields.
/// The default Chat Agent has no row; its key is <see cref="ChatAgentDeskConsts.HomeKey"/>.
/// </summary>
public class ChatAgentProfile : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const int MinimumScheduleMinutes = 10;

    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid OwnerUserId { get; protected set; }

    public virtual string Name { get; protected set; } = string.Empty;

    public virtual string Key { get; protected set; } = string.Empty;

    public virtual string StandingInstructions { get; protected set; } = string.Empty;

    public virtual bool IsPaused { get; protected set; }

    public virtual Guid? CurrentSessionId { get; protected set; }

    protected ChatAgentProfile()
    {
    }

    public ChatAgentProfile(Guid id, Guid? tenantId, Guid ownerUserId, string name, string key, string standingInstructions)
        : base(id)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        Rename(name);
        Key = Check.NotNullOrWhiteSpace(key, nameof(key), ChatAgentDeskConsts.MaxKeyLength);
        ReplaceInstructions(standingInstructions);
    }

    public virtual void Rename(string name) =>
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), ChatAgentDeskConsts.MaxNameLength);

    public virtual void ReplaceInstructions(string standingInstructions) =>
        StandingInstructions = Check.Length(
            standingInstructions ?? string.Empty,
            nameof(standingInstructions),
            ChatAgentDeskConsts.MaxInstructionsLength);

    public virtual void Pause() => IsPaused = true;

    public virtual void Resume() => IsPaused = false;

    public virtual void RememberSession(Guid sessionId) => CurrentSessionId = sessionId;
}

public class ChatAgentSkill : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid OwnerUserId { get; protected set; }

    /// <summary>Null means every agent this user owns, including the default Chat Agent.</summary>
    public virtual Guid? AgentProfileId { get; protected set; }

    public virtual string Name { get; protected set; } = string.Empty;

    public virtual string WhenToUse { get; protected set; } = string.Empty;

    public virtual string Steps { get; protected set; } = string.Empty;

    public virtual string ApprovalActions { get; protected set; } = string.Empty;

    protected ChatAgentSkill()
    {
    }

    public ChatAgentSkill(
        Guid id,
        Guid? tenantId,
        Guid ownerUserId,
        Guid? agentProfileId,
        string name,
        string whenToUse,
        string steps,
        string approvalActions)
        : base(id)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        AgentProfileId = agentProfileId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), ChatAgentDeskConsts.MaxNameLength);
        WhenToUse = Check.Length(whenToUse ?? string.Empty, nameof(whenToUse), ChatAgentDeskConsts.MaxInstructionsLength);
        Steps = Check.NotNullOrWhiteSpace(steps, nameof(steps), ChatAgentDeskConsts.MaxInstructionsLength);
        ApprovalActions = Check.Length(approvalActions ?? string.Empty, nameof(approvalActions), ChatAgentDeskConsts.MaxNameLength);
    }
}

public class ChatAgentRoutine : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid OwnerUserId { get; protected set; }

    public virtual Guid? AgentProfileId { get; protected set; }

    public virtual Guid SessionId { get; protected set; }

    public virtual Guid? SkillId { get; protected set; }

    public virtual string Instruction { get; protected set; } = string.Empty;

    public virtual int? IntervalMinutes { get; protected set; }

    public virtual int? DayOfWeek { get; protected set; }

    public virtual int? Hour { get; protected set; }

    public virtual int? Minute { get; protected set; }

    public virtual string TimeZoneId { get; protected set; } = "UTC";

    public virtual string? EventName { get; protected set; }

    public virtual string? SubjectRef { get; protected set; }

    /// <summary>Null keeps the legacy clock or interval path. A value is the new repeat.</summary>
    public virtual int? RepeatKind { get; protected set; }

    public virtual int? RepeatEvery { get; protected set; }

    public virtual bool IsPaused { get; protected set; }

    public virtual DateTime? NextRunAt { get; protected set; }

    protected ChatAgentRoutine()
    {
    }

    public ChatAgentRoutine(
        Guid id,
        Guid? tenantId,
        Guid ownerUserId,
        Guid? agentProfileId,
        Guid sessionId,
        string instruction,
        string timeZoneId)
        : base(id)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        AgentProfileId = agentProfileId;
        SessionId = sessionId;
        Instruction = Check.NotNullOrWhiteSpace(instruction, nameof(instruction), ChatAgentDeskConsts.MaxInstructionsLength);
        TimeZoneId = string.IsNullOrWhiteSpace(timeZoneId) ? "UTC" : timeZoneId.Trim();
    }

    public virtual void AttachSkill(Guid? skillId) => SkillId = skillId;

    public virtual void SetInterval(int minutes, DateTime now)
    {
        if (minutes < ChatAgentProfile.MinimumScheduleMinutes)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope)
                .WithData("MinimumMinutes", ChatAgentProfile.MinimumScheduleMinutes);
        }

        IntervalMinutes = minutes;
        DayOfWeek = null;
        Hour = null;
        Minute = null;
        EventName = null;
        RepeatKind = null;
        RepeatEvery = null;
        NextRunAt = now.AddMinutes(minutes);
    }

    public virtual void SetClock(int? dayOfWeek, int hour, int minute, DateTime now)
    {
        DayOfWeek = dayOfWeek;
        Hour = hour;
        Minute = minute;
        IntervalMinutes = null;
        EventName = null;
        RepeatKind = null;
        RepeatEvery = null;
        NextRunAt = NextClock(now);
    }

    public virtual void SetRepeat(ChatAgentRepeatKind kind, int hour, int minute, int? every, DateTime now)
    {
        if (hour is < 0 or > 23 || minute is < 0 or > 59)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope);
        }

        if (kind == ChatAgentRepeatKind.Minutes && (every is not int || every < ChatAgentRepeatRules.MinimumMinutes))
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope)
                .WithData("MinimumMinutes", ChatAgentRepeatRules.MinimumMinutes);
        }

        if (kind == ChatAgentRepeatKind.Hours && (every is not int || every < ChatAgentRepeatRules.MinimumHours))
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentToolScope)
                .WithData("MinimumHours", ChatAgentRepeatRules.MinimumHours);
        }

        Hour = hour;
        Minute = minute;
        DayOfWeek = null;
        IntervalMinutes = null;
        EventName = null;
        RepeatKind = (int)kind;
        RepeatEvery = kind is ChatAgentRepeatKind.Minutes or ChatAgentRepeatKind.Hours ? every : null;
        NextRunAt = NextClock(now);
    }

    public virtual void UseTimeZone(string? timeZoneId)
    {
        if (!string.IsNullOrWhiteSpace(timeZoneId))
        {
            TimeZoneId = timeZoneId.Trim();
        }
    }

    public virtual void SetEvent(string eventName, string? subjectRef)
    {
        EventName = Check.NotNullOrWhiteSpace(eventName, nameof(eventName), ChatAgentDeskConsts.MaxNameLength);
        SubjectRef = string.IsNullOrWhiteSpace(subjectRef) ? null : subjectRef.Trim();
        IntervalMinutes = null;
        RepeatKind = null;
        RepeatEvery = null;
        NextRunAt = null;
    }

    public virtual void Pause() => IsPaused = true;

    public virtual void Resume(DateTime now)
    {
        IsPaused = false;
        if (EventName == null && NextRunAt == null)
        {
            NextRunAt = IntervalMinutes is int minutes
                ? now.AddMinutes(minutes)
                : NextClock(now);
        }
    }

    public virtual void MarkRan(DateTime now)
    {
        if (RepeatKind is int kindValue)
        {
            switch ((ChatAgentRepeatKind)kindValue)
            {
                case ChatAgentRepeatKind.None:
                    NextRunAt = null;
                    IsPaused = true;
                    return;
                case ChatAgentRepeatKind.Minutes:
                    NextRunAt = now.AddMinutes(RepeatEvery ?? ChatAgentRepeatRules.MinimumMinutes);
                    return;
                case ChatAgentRepeatKind.Hours:
                    NextRunAt = now.AddHours(RepeatEvery ?? ChatAgentRepeatRules.MinimumHours);
                    return;
                case ChatAgentRepeatKind.Daily:
                    NextRunAt = NextClock(now.AddMinutes(1));
                    return;
                case ChatAgentRepeatKind.Weekly:
                    NextRunAt = ShiftClock(now, days: 7);
                    return;
                case ChatAgentRepeatKind.Monthly:
                    NextRunAt = ShiftClock(now, months: 1);
                    return;
                case ChatAgentRepeatKind.Yearly:
                    NextRunAt = ShiftClock(now, years: 1);
                    return;
            }
        }

        if (IntervalMinutes is int minutes)
        {
            NextRunAt = now.AddMinutes(minutes);
            return;
        }

        if (Hour is int)
        {
            NextRunAt = NextClock(now.AddMinutes(1));
        }
    }

    private DateTime NextClock(DateTime now)
    {
        var zone = TimeZoneInfo.Utc;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
        }
        catch (InvalidTimeZoneException)
        {
        }

        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(now, DateTimeKind.Utc), zone);
        var candidate = new DateTime(local.Year, local.Month, local.Day, Hour ?? 0, Minute ?? 0, 0, DateTimeKind.Unspecified);
        if (candidate <= local)
        {
            candidate = candidate.AddDays(1);
        }

        if (DayOfWeek is int day)
        {
            while ((int)candidate.DayOfWeek != day)
            {
                candidate = candidate.AddDays(1);
            }
        }

        return TimeZoneInfo.ConvertTimeToUtc(candidate, zone);
    }

    private DateTime ShiftClock(DateTime now, int days = 0, int months = 0, int years = 0)
    {
        var zone = ResolveZone();
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(now, DateTimeKind.Utc), zone);
        var shifted = local.AddDays(days).AddMonths(months).AddYears(years);
        var day = Math.Min(shifted.Day, DateTime.DaysInMonth(shifted.Year, shifted.Month));
        var candidate = new DateTime(shifted.Year, shifted.Month, day, Hour ?? 0, Minute ?? 0, 0, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(candidate, zone);
    }

    private TimeZoneInfo ResolveZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public virtual void ReplaceInstruction(string instruction) =>
        Instruction = Check.NotNullOrWhiteSpace(instruction, nameof(instruction), ChatAgentDeskConsts.MaxInstructionsLength);
}

/// <summary>
/// One helpdesk project for a desk, including the home agent where <see cref="AgentProfileId"/> is null.
/// </summary>
public class ChatAgentDeskBinding : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid OwnerUserId { get; protected set; }

    public virtual Guid? AgentProfileId { get; protected set; }

    public virtual Guid? HelpDeskProjectId { get; protected set; }

    protected ChatAgentDeskBinding()
    {
    }

    public ChatAgentDeskBinding(Guid id, Guid? tenantId, Guid ownerUserId, Guid? agentProfileId)
        : base(id)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        AgentProfileId = agentProfileId;
    }

    public virtual void SetProject(Guid? projectId) => HelpDeskProjectId = projectId;
}

/// <summary>
/// A calendar the desk may use. The default named calendar cannot be detached.
/// </summary>
public class ChatAgentCalendarLink : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid OwnerUserId { get; protected set; }

    public virtual Guid? AgentProfileId { get; protected set; }

    public virtual Guid CalendarId { get; protected set; }

    public virtual bool IsDefault { get; protected set; }

    protected ChatAgentCalendarLink()
    {
    }

    public ChatAgentCalendarLink(
        Guid id,
        Guid? tenantId,
        Guid ownerUserId,
        Guid? agentProfileId,
        Guid calendarId,
        bool isDefault)
        : base(id)
    {
        TenantId = tenantId;
        OwnerUserId = ownerUserId;
        AgentProfileId = agentProfileId;
        CalendarId = calendarId;
        IsDefault = isDefault;
    }
}

public static class ChatAgentDeskConsts
{
    public const string HomeKey = "home";
    public const int MaxNameLength = 128;
    public const int MaxKeyLength = 64;
    public const int MaxInstructionsLength = 8000;
}
