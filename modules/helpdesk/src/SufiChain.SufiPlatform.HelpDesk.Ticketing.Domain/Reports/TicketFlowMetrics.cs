using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Reports;

public sealed record FlowTicket(Guid Id, string Number, DateTime CreatedAt);

public sealed record FlowStatus(Guid Id, string Key, string Name, int SortOrder, bool IsInitial, bool IsFinal, bool IsCancelled);

public sealed record FlowHistory(Guid TicketId, Guid ToStatusId, DateTime At);

public sealed record CumulativeFlowStatus(Guid StatusId, string Key, string Name, int SortOrder);

public sealed record CumulativeFlowCount(Guid StatusId, int Count);

public sealed record CumulativeFlowDay(DateTime Date, IReadOnlyList<CumulativeFlowCount> Counts);

public sealed record CumulativeFlowReport(
    DateTime From,
    DateTime To,
    IReadOnlyList<CumulativeFlowStatus> Statuses,
    IReadOnlyList<CumulativeFlowDay> Days);

public sealed record CycleTimeItem(Guid TicketId, string Number, DateTime StartedAt, DateTime CompletedAt, int Minutes);

public sealed record CycleTimeReport(int CompletedCount, int? AverageMinutes, int? MedianMinutes, IReadOnlyList<CycleTimeItem> Items);

/// <summary>
/// Cumulative flow and cycle time from 13.0a status history.
/// Cycle time starts when the ticket first leaves an initial status and ends at the first final status that is not cancelled.
/// </summary>
public static class TicketFlowMetrics
{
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

    public static CumulativeFlowReport BuildCumulativeFlow(
        DateTime from,
        DateTime to,
        IReadOnlyList<FlowTicket> tickets,
        IReadOnlyList<FlowStatus> statuses,
        IReadOnlyList<FlowHistory> history)
    {
        var start = UtcDate(from);
        var end = UtcDate(to);
        EnsureRange(start, end);

        var orderedStatuses = statuses
            .OrderBy(status => status.SortOrder)
            .ThenBy(status => status.Name, StringComparer.OrdinalIgnoreCase)
            .Select(status => new CumulativeFlowStatus(status.Id, status.Key, status.Name, status.SortOrder))
            .ToList();
        var historyByTicket = history
            .GroupBy(row => row.TicketId)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.At).ToList());

        var days = new List<CumulativeFlowDay>();
        for (var day = start; day <= end; day = day.AddDays(1))
        {
            var endExclusive = day.AddDays(1);
            var counts = orderedStatuses.ToDictionary(status => status.StatusId, _ => 0);
            foreach (var ticket in tickets)
            {
                if (ToUtc(ticket.CreatedAt) >= endExclusive)
                {
                    continue;
                }

                if (!historyByTicket.TryGetValue(ticket.Id, out var rows))
                {
                    continue;
                }

                FlowHistory? latest = null;
                foreach (var row in rows)
                {
                    if (ToUtc(row.At) < endExclusive)
                    {
                        latest = row;
                    }
                }

                if (latest != null && counts.ContainsKey(latest.ToStatusId))
                {
                    counts[latest.ToStatusId]++;
                }
            }

            days.Add(new CumulativeFlowDay(
                day,
                counts.Select(pair => new CumulativeFlowCount(pair.Key, pair.Value)).ToList()));
        }

        return new CumulativeFlowReport(start, end, orderedStatuses, days);
    }

    public static CycleTimeReport BuildCycleTime(
        IReadOnlyList<FlowTicket> tickets,
        IReadOnlyList<FlowStatus> statuses,
        IReadOnlyList<FlowHistory> history)
    {
        var statusMap = statuses.ToDictionary(status => status.Id);
        var historyByTicket = history
            .GroupBy(row => row.TicketId)
            .ToDictionary(group => group.Key, group => group.OrderBy(row => row.At).ToList());
        var items = new List<CycleTimeItem>();

        foreach (var ticket in tickets)
        {
            if (!historyByTicket.TryGetValue(ticket.Id, out var rows))
            {
                continue;
            }

            DateTime? startedAt = null;
            DateTime? completedAt = null;
            foreach (var row in rows)
            {
                if (!statusMap.TryGetValue(row.ToStatusId, out var status))
                {
                    continue;
                }

                if (startedAt == null && !status.IsInitial && !status.IsCancelled)
                {
                    startedAt = ToUtc(row.At);
                }

                if (status.IsFinal && !status.IsCancelled)
                {
                    completedAt = ToUtc(row.At);
                    break;
                }
            }

            if (completedAt == null)
            {
                continue;
            }

            var started = startedAt.HasValue && startedAt.Value < completedAt.Value
                ? startedAt.Value
                : ToUtc(ticket.CreatedAt);
            if (started > completedAt.Value)
            {
                started = completedAt.Value;
            }

            var minutes = (int)Math.Round((completedAt.Value - started).TotalMinutes, MidpointRounding.AwayFromZero);
            if (minutes < 0)
            {
                minutes = 0;
            }

            items.Add(new CycleTimeItem(ticket.Id, ticket.Number, started, completedAt.Value, minutes));
        }

        items.Sort(static (left, right) => left.CompletedAt.CompareTo(right.CompletedAt));
        int? average = null;
        int? median = null;
        if (items.Count > 0)
        {
            average = (int)Math.Round(items.Average(item => item.Minutes), MidpointRounding.AwayFromZero);
            var ordered = items.Select(item => item.Minutes).OrderBy(value => value).ToList();
            median = ordered.Count % 2 == 1
                ? ordered[ordered.Count / 2]
                : (int)Math.Round((ordered[(ordered.Count / 2) - 1] + ordered[ordered.Count / 2]) / 2d, MidpointRounding.AwayFromZero);
        }

        return new CycleTimeReport(items.Count, average, median, items);
    }

    private static void EnsureRange(DateTime from, DateTime to)
    {
        if (to < from || (to - from).TotalDays > TicketingConsts.MaxReportRangeDays)
        {
            throw new BusinessException(TicketingErrorCodes.ReportRangeInvalid);
        }
    }

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
}
