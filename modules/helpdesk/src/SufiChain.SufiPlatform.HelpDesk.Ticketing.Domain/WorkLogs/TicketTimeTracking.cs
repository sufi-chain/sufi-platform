using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;

/// <summary>
/// Minutes, user, and calendar date rules shared by work logs and the ticket rollup.
/// A later budget phase can sum <see cref="TicketWorkLog"/> rows without reading the UI.
/// </summary>
public static class TicketTimeTracking
{
    public static DateTime NormalizeWorkDate(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        if (utc.Year < 1970 || utc.Year > 2100)
        {
            throw new BusinessException(TicketingErrorCodes.WorkLogDateInvalid);
        }

        return new DateTime(utc.Year, utc.Month, utc.Day, 0, 0, 0, DateTimeKind.Utc);
    }

    public static int RequireMinutes(int minutes)
    {
        if (minutes <= 0 || minutes > TicketingConsts.MaxWorkLogMinutes)
        {
            throw new BusinessException(TicketingErrorCodes.WorkLogMinutesInvalid)
                .WithData("Minutes", minutes);
        }

        return minutes;
    }

    public static Guid RequireUser(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.WorkLogUserRequired);
        }

        return userId;
    }

    public static string? NormalizeNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var trimmed = note.Trim();
        if (trimmed.Length > TicketingConsts.MaxWorkLogNoteLength)
        {
            throw new BusinessException(TicketingErrorCodes.WorkLogNoteTooLong);
        }

        return trimmed;
    }

    /// <summary>
    /// When the caller sets a remaining estimate, that value wins (including clearing it).
    /// Otherwise a logged block reduces a known remaining estimate and never goes below zero.
    /// </summary>
    public static int? NextRemaining(int? current, int loggedMinutes, bool setRemaining, int? explicitRemaining)
    {
        RequireMinutes(loggedMinutes);
        if (setRemaining)
        {
            if (explicitRemaining is < 0)
            {
                throw new BusinessException(TicketingErrorCodes.WorkLogMinutesInvalid)
                    .WithData("Minutes", explicitRemaining);
            }

            return explicitRemaining;
        }

        if (current is null)
        {
            return null;
        }

        var next = current.Value - loggedMinutes;
        return next < 0 ? 0 : next;
    }

    public static int Sum(IEnumerable<int> minutes)
    {
        var total = 0;
        foreach (var value in minutes)
        {
            if (value < 0)
            {
                throw new BusinessException(TicketingErrorCodes.WorkLogMinutesInvalid)
                    .WithData("Minutes", value);
            }

            total = checked(total + value);
        }

        return total;
    }
}
