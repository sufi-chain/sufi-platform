using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Volo.Abp;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.Calendar.Events;
using Volo.Abp.EntityFrameworkCore.Modeling;
using SufiChain.SufiPlatform.Calendar;

namespace SufiChain.SufiPlatform.Calendar.EntityFrameworkCore;

public static class CalendarDbContextModelCreatingExtensions
{
    public static void ConfigureSufiCalendar(this ModelBuilder builder)
    {
        Check.NotNull(builder, nameof(builder));

        builder.Entity<Calendars.Calendar>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "Calendars", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Name).IsRequired().HasMaxLength(CalendarConsts.MaxNameLength);
            b.Property(x => x.TimeZoneId).IsRequired().HasMaxLength(CalendarConsts.MaxTimeZoneIdLength);
            b.Property(x => x.OwnerName).HasMaxLength(CalendarConsts.MaxOwnerNameLength);
            b.Property(x => x.Color).IsRequired().HasMaxLength(CalendarConsts.MaxColorLength).HasDefaultValue(CalendarConsts.DefaultColor);
            b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(32);
            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.Kind);
            b.HasIndex(x => new { x.TenantId, x.Kind, x.IsDefault });
            b.HasIndex(x => x.OwnerUserId);

            b.HasMany(x => x.WorkingHourRules).WithOne().HasForeignKey(x => x.CalendarId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Exceptions).WithOne().HasForeignKey(x => x.CalendarId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Inheritances).WithOne().HasForeignKey(x => x.CalendarId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CalendarInheritance>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "CalendarInheritances", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex(x => x.CalendarId);
            b.HasIndex(x => x.ParentCalendarId);
            b.HasIndex(x => new { x.CalendarId, x.ParentCalendarId }).IsUnique();
        });

        builder.Entity<CalendarShare>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "CalendarShares", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.CalendarId);
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => new { x.CalendarId, x.UserId }).IsUnique();
            b.HasOne<Calendars.Calendar>()
                .WithMany()
                .HasForeignKey(x => x.CalendarId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<WorkingHourRule>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "WorkingHourRules", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.DayOfWeek).HasConversion<string>().HasMaxLength(16);
            b.Property(x => x.StartTime).HasConversion(v => v.ToTimeSpan(), v => TimeOnly.FromTimeSpan(v));
            b.Property(x => x.EndTime).HasConversion(v => v.ToTimeSpan(), v => TimeOnly.FromTimeSpan(v));
            b.Property(x => x.DisplayOrder);
            b.HasIndex(x => x.CalendarId);
            b.HasIndex(x => new { x.CalendarId, x.DisplayOrder });
            b.HasIndex(x => new { x.CalendarId, x.DayOfWeek });
        });

        builder.Entity<CalendarException>(b =>
        {
            var workingHourRangeListComparer = new ValueComparer<List<WorkingHourRange>>(
                (left, right) => ReferenceEquals(left, right) || (left != null && right != null && left.SequenceEqual(right)),
                ranges => ranges == null ? 0 : ranges.Aggregate(0, (hashCode, range) => HashCode.Combine(hashCode, range.GetHashCode())),
                ranges => ranges == null ? new List<WorkingHourRange>() : ranges.ToList());

            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "Exceptions", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Date).HasConversion(v => v.ToDateTime(TimeOnly.MinValue), v => DateOnly.FromDateTime(v));
            b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.Description).HasMaxLength(CalendarConsts.MaxDescriptionLength);
            var rangesProperty = b.Property(x => x.Ranges)
                .HasConversion(
                    v => System.Text.Json.JsonSerializer.Serialize(v, (System.Text.Json.JsonSerializerOptions?)null),
                    v => System.Text.Json.JsonSerializer.Deserialize<List<WorkingHourRange>>(v, (System.Text.Json.JsonSerializerOptions?)null) ?? new List<WorkingHourRange>());
            rangesProperty.Metadata.SetValueComparer(workingHourRangeListComparer);

            b.HasIndex(x => x.CalendarId);
            b.HasIndex(x => new { x.CalendarId, x.Date });
        });

        builder.Entity<CalendarEvent>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "Events", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Title).IsRequired().HasMaxLength(EventConsts.MaxTitleLength);
            b.Property(x => x.TimeZoneId).IsRequired().HasMaxLength(EventConsts.MaxTimeZoneIdLength);
            b.Property(x => x.Location).HasMaxLength(EventConsts.MaxLocationLength);
            b.Property(x => x.Description).HasMaxLength(EventConsts.MaxDescriptionLength);
            b.Property(x => x.Color).HasMaxLength(EventConsts.MaxColorLength);
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.SourceType).HasMaxLength(EventConsts.MaxSourceTypeLength);
            b.Property(x => x.SourceId).HasMaxLength(EventConsts.MaxSourceIdLength);

            b.HasOne(x => x.RecurrenceRule).WithOne().HasForeignKey<RecurrenceRule>(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.OccurrenceExceptions).WithOne().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Attendees).WithOne().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Reminders).WithOne().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(x => x.TenantId);
            b.HasIndex(x => x.CalendarId);
            b.HasIndex(x => new { x.CalendarId, x.StartUtc, x.EndUtc });
            b.HasIndex(x => new { x.SourceType, x.SourceId });
        });

        builder.Entity<RecurrenceRule>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "RecurrenceRules", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Rule).IsRequired().HasMaxLength(EventConsts.MaxRecurrenceRuleLength);
            b.Property(x => x.Frequency).IsRequired().HasMaxLength(EventConsts.MaxRecurrenceFrequencyLength);
            b.HasIndex(x => x.EventId).IsUnique();
        });

        builder.Entity<EventOccurrenceException>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "EventOccurrenceExceptions", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.HasIndex(x => x.EventId);
            b.HasIndex(x => new { x.EventId, x.OriginalStartUtc });
        });

        builder.Entity<EventAttendee>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "EventAttendees", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Email).HasMaxLength(EventConsts.MaxAttendeeEmailLength);
            b.Property(x => x.DisplayName).IsRequired().HasMaxLength(EventConsts.MaxAttendeeDisplayNameLength);
            b.Property(x => x.Role).HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.RsvpStatus).HasConversion<string>().HasMaxLength(32);
            b.HasIndex(x => x.EventId);
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => x.Email);
        });

        builder.Entity<EventReminder>(b =>
        {
            b.ToTable(SufiCalendarDbProperties.DbTablePrefix + "EventReminders", SufiCalendarDbProperties.DbSchema);
            b.ConfigureByConvention();

            b.Property(x => x.Channel).HasConversion<string>().HasMaxLength(32);
            // SQL Server `time` is 00:00:00 through 23:59:59. A reminder is a negative offset
            // (15 minutes before is -00:15:00) and may be up to 30 days, so store ticks.
            b.Property(x => x.Offset)
                .HasConversion(value => value.Ticks, ticks => TimeSpan.FromTicks(ticks))
                .HasColumnType("bigint");
            b.Property(x => x.SkipReason).HasMaxLength(EventConsts.MaxSkipReasonLength);
            b.HasIndex(x => x.EventId);
            b.HasIndex(x => x.AttendeeId);
            b.HasIndex(x => x.SentAtUtc);
        });
    }
}