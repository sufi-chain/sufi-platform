using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public interface ITicketBoardMoveAppService : IApplicationService
{
    Task<TicketBoardMoveResultDto> MoveAsync(MoveTicketOnBoardInput input);
}

public class MoveTicketOnBoardInput
{
    public Guid BoardId { get; set; }

    public Guid TicketId { get; set; }

    public Guid ToWorkflowStatusId { get; set; }

    public TicketBoardRankPlace Place { get; set; } = TicketBoardRankPlace.End;

    public Guid? BeforeTicketId { get; set; }

    public string? Comment { get; set; }

    public Dictionary<string, string?>? Fields { get; set; }
}

public class TicketBoardMoveResultDto
{
    public Guid TicketId { get; set; }

    public Guid WorkflowStatusId { get; set; }

    public string? BoardRank { get; set; }

    public bool WipWarning { get; set; }
}
