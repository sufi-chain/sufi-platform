using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public class TicketSprintDto : EntityDto<Guid>
{
    public Guid ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Goal { get; set; }

    public DateTime StartOn { get; set; }

    public DateTime EndOn { get; set; }

    public TicketSprintState State { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }
}

public class SaveTicketSprintInput
{
    public Guid ProjectId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Goal { get; set; }

    public DateTime StartOn { get; set; }

    public DateTime EndOn { get; set; }
}

public class CompleteTicketSprintInput
{
    public Guid? MoveUnfinishedToSprintId { get; set; }
}

public class SprintTicketIdsInput
{
    public List<Guid> TicketIds { get; set; } = [];
}

public class SetTicketEstimateInput
{
    public decimal? StoryPoints { get; set; }

    public int? OriginalEstimateMinutes { get; set; }
}

public class GetSprintBoardInput
{
    public Guid ProjectId { get; set; }

    public Guid? BurndownSprintId { get; set; }

    public int SkipCount { get; set; }

    public int MaxResultCount { get; set; } = 50;
}

public class TicketPlanningItemDto : EntityDto<Guid>
{
    public string Number { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public Guid? SprintId { get; set; }

    public decimal? StoryPoints { get; set; }

    public int? OriginalEstimateMinutes { get; set; }

    public bool IsFinal { get; set; }

    public bool IsCancelled { get; set; }

    public string WorkflowStatusName { get; set; } = string.Empty;
}

public class TicketSprintBurndownPointDto
{
    public DateTime Day { get; set; }

    public decimal Ideal { get; set; }

    public decimal Remaining { get; set; }
}

public class TicketSprintBurndownDto
{
    public Guid SprintId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Commitment { get; set; }

    public List<TicketSprintBurndownPointDto> Points { get; set; } = [];
}

public class TicketVelocityBarDto
{
    public Guid SprintId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal CommittedPoints { get; set; }

    public decimal CompletedPoints { get; set; }
}

public class TicketSprintBoardDto
{
    public List<TicketSprintDto> Sprints { get; set; } = [];

    public PagedResultDto<TicketPlanningItemDto> Backlog { get; set; } = new();

    public TicketSprintBurndownDto? Burndown { get; set; }

    public List<TicketVelocityBarDto> Velocity { get; set; } = [];
}

public class TicketEpicProgressDto
{
    public Guid EpicTicketId { get; set; }

    public string Subject { get; set; } = string.Empty;

    public int ChildCount { get; set; }

    public int DoneCount { get; set; }

    public decimal TotalPoints { get; set; }

    public decimal DonePoints { get; set; }

    public int TotalEstimateMinutes { get; set; }

    public int DoneEstimateMinutes { get; set; }

    public decimal ProgressPercent { get; set; }
}
