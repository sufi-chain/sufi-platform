namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.WorkLogs;

public static class TicketTimesheetBuckets
{
    public static TicketTimesheetDto Build(
        IReadOnlyList<TicketWorkLogDto> rows,
        IReadOnlyDictionary<Guid, string> userNames)
    {
        return new TicketTimesheetDto
        {
            TotalMinutes = rows.Sum(row => row.Minutes),
            TicketCount = rows.Select(row => row.TicketId).Distinct().Count(),
            ByDay = rows
                .GroupBy(row => row.WorkDate.Date)
                .OrderBy(group => group.Key)
                .Select(group => new TicketTimesheetBucketDto
                {
                    Key = group.Key.ToString("yyyy-MM-dd"),
                    Label = group.Key.ToString("yyyy-MM-dd"),
                    Minutes = group.Sum(row => row.Minutes)
                })
                .ToList(),
            ByTicket = rows
                .GroupBy(row => row.TicketId)
                .OrderByDescending(group => group.Sum(row => row.Minutes))
                .Take(8)
                .Select(group => new TicketTimesheetBucketDto
                {
                    Key = group.Key.ToString(),
                    Label = group.First().TicketNumber,
                    Minutes = group.Sum(row => row.Minutes)
                })
                .ToList(),
            ByProject = rows
                .GroupBy(row => row.ProjectId)
                .OrderByDescending(group => group.Sum(row => row.Minutes))
                .Select(group => new TicketTimesheetBucketDto
                {
                    Key = group.Key?.ToString() ?? string.Empty,
                    Label = group.Key?.ToString() ?? string.Empty,
                    Minutes = group.Sum(row => row.Minutes)
                })
                .ToList(),
            ByUser = rows
                .GroupBy(row => row.UserId)
                .OrderByDescending(group => group.Sum(row => row.Minutes))
                .Select(group => new TicketTimesheetBucketDto
                {
                    Key = group.Key.ToString(),
                    Label = userNames.TryGetValue(group.Key, out var name) && !string.IsNullOrWhiteSpace(name)
                        ? name
                        : group.Key.ToString()[..8],
                    Minutes = group.Sum(row => row.Minutes)
                })
                .ToList()
        };
    }
}
