using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public interface ITicketSprintBoardAppService : IApplicationService
{
    Task<TicketSprintBoardHeaderDto> GetHeaderAsync(GetTicketSprintBoardHeaderInput input);
}

public class GetTicketSprintBoardHeaderInput
{
    public Guid BoardId { get; set; }

    /// <summary>Empty or <see cref="TicketSprintBoardSelection.Active"/> opens the active sprint.</summary>
    public string? Selection { get; set; }
}

public class TicketSprintBoardOptionDto
{
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public TicketSprintState? State { get; set; }
}

public class TicketSprintBoardHeaderDto
{
    public bool Applies { get; set; }

    public Guid ProjectId { get; set; }

    public bool Backlog { get; set; }

    public Guid? SprintId { get; set; }

    public string Selection { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Goal { get; set; }

    public DateTime? StartOn { get; set; }

    public DateTime? EndOn { get; set; }

    public TicketSprintState? State { get; set; }

    public decimal ProgressPercent { get; set; }

    public bool CanStart { get; set; }

    public bool CanComplete { get; set; }

    public List<TicketSprintBoardOptionDto> Options { get; set; } = [];
}
