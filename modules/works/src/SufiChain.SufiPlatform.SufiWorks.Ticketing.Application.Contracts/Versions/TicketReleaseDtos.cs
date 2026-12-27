using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

public class TicketVersionDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime? ReleaseDate { get; set; }

    public DateTime? ReleasedAt { get; set; }

    public TicketVersionState State { get; set; }

    public int SortOrder { get; set; }
}

public class SaveTicketVersionInput
{
    public Guid ProjectId { get; set; }

    [Required]
    [StringLength(TicketingConsts.MaxVersionNameLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(TicketingConsts.MaxVersionDescriptionLength)]
    public string? Description { get; set; }

    public DateTime? ReleaseDate { get; set; }

    public int SortOrder { get; set; }
}

public class TicketComponentDto
{
    public Guid Id { get; set; }

    public Guid ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? LeadUserId { get; set; }

    public bool IsActive { get; set; }
}

public class SaveTicketComponentInput
{
    public Guid ProjectId { get; set; }

    [Required]
    [StringLength(TicketingConsts.MaxComponentNameLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(TicketingConsts.MaxComponentDescriptionLength)]
    public string? Description { get; set; }

    public Guid? LeadUserId { get; set; }

    public bool IsActive { get; set; } = true;
}

public class TicketPlanningLinksDto
{
    public Guid TicketId { get; set; }

    public List<Guid> FixVersionIds { get; set; } = new();

    public List<Guid> ComponentIds { get; set; } = new();
}

public class SetTicketPlanningLinksInput
{
    public List<Guid> FixVersionIds { get; set; } = new();

    public List<Guid> ComponentIds { get; set; } = new();
}

public class TicketRoadmapEventDto
{
    public Guid VersionId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime? ReleaseDate { get; set; }

    public DateTime? ReleasedAt { get; set; }

    public TicketVersionState State { get; set; }

    public int TicketCount { get; set; }

    public bool ReadOnly { get; set; } = true;

    public string CalendarUrl { get; set; } = TicketingConsts.CalendarModuleUrl;

    public string SourceType { get; set; } = TicketingConsts.VersionCalendarSourceType;

    public string SourceId { get; set; } = string.Empty;
}

public class TicketRoadmapDto
{
    public Guid ProjectId { get; set; }

    public string CalendarUrl { get; set; } = TicketingConsts.CalendarModuleUrl;

    public List<TicketRoadmapEventDto> Events { get; set; } = new();
}
