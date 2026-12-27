namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

public sealed record RoadmapVersionInput(
    Guid Id,
    string Name,
    string? Description,
    DateTime? ReleaseDate,
    DateTime? ReleasedAt,
    TicketVersionState State,
    int SortOrder,
    int TicketCount);

public sealed record RoadmapEvent(
    Guid VersionId,
    string Name,
    string? Description,
    DateTime? ReleaseDate,
    DateTime? ReleasedAt,
    TicketVersionState State,
    int TicketCount,
    bool ReadOnly,
    string CalendarUrl,
    string SourceType,
    string SourceId);

/// <summary>
/// Version release dates as read-only roadmap events. Each event links to the platform Calendar module.
/// This planner does not create or edit Calendar rows.
/// </summary>
public static class TicketRoadmapPlanner
{
    public static IReadOnlyList<RoadmapEvent> Build(IEnumerable<RoadmapVersionInput> versions)
    {
        return versions
            .OrderBy(version => version.ReleaseDate ?? DateTime.MaxValue)
            .ThenBy(version => version.SortOrder)
            .ThenBy(version => version.Name, StringComparer.OrdinalIgnoreCase)
            .Select(version => new RoadmapEvent(
                version.Id,
                version.Name,
                version.Description,
                version.ReleaseDate,
                version.ReleasedAt,
                version.State,
                version.TicketCount,
                ReadOnly: true,
                CalendarUrl: TicketingConsts.CalendarModuleUrl,
                SourceType: TicketingConsts.VersionCalendarSourceType,
                SourceId: version.Id.ToString("D")))
            .ToList();
    }
}
