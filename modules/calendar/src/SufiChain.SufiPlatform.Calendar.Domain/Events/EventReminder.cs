using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.Calendar.Events;

public class EventReminder : Entity<Guid>
{
    public virtual Guid EventId { get; private set; }

    public virtual TimeSpan Offset { get; private set; }

    public virtual ReminderChannel Channel { get; private set; }

    public virtual Guid? AttendeeId { get; private set; }

    public virtual DateTime? SentAtUtc { get; private set; }

    public virtual string? SkipReason { get; private set; }

    protected EventReminder()
    {
    }

    public EventReminder(Guid id, Guid eventId, TimeSpan offset, ReminderChannel channel, Guid? attendeeId = null)
        : base(id)
    {
        EventId = eventId;
        SetOffset(offset);
        Channel = channel;
        AttendeeId = attendeeId;
    }

    public virtual void SetOffset(TimeSpan offset)
    {
        if (offset > TimeSpan.Zero || offset < TimeSpan.FromDays(-EventConsts.MaxReminderOffsetDays))
        {
            throw new BusinessException(CalendarErrorCodes.InvalidReminderOffset);
        }

        Offset = offset;
    }

    public virtual void MarkSent(DateTime sentAtUtc)
    {
        SentAtUtc = DateTime.SpecifyKind(sentAtUtc, DateTimeKind.Utc);
    }

    /// <summary>
    /// Consumes a reminder that will not be delivered. <see cref="SentAtUtc"/> is set so the
    /// unsent query stops reloading the event.
    /// </summary>
    public virtual void MarkSkipped(DateTime skippedAtUtc, string reason)
    {
        SentAtUtc = DateTime.SpecifyKind(skippedAtUtc, DateTimeKind.Utc);
        SkipReason = Check.NotNullOrWhiteSpace(reason, nameof(reason), EventConsts.MaxSkipReasonLength);
    }

    public virtual void ResetDispatch()
    {
        SentAtUtc = null;
        SkipReason = null;
    }
}
