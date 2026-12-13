using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public interface ITicketBoardLaneAppService : IApplicationService
{
    Task<TicketBoardColumnResultDto> GetColumnAsync(GetTicketBoardColumnInput input, CancellationToken cancellationToken = default);

    Task<TicketBoardSavedQueryCheckDto> CheckSavedQueryAsync(string? query, CancellationToken cancellationToken = default);

    Task<List<TicketSwimlaneSourceDto>> GetAncestorsAsync(
        Guid projectId,
        List<Guid> ticketIds,
        CancellationToken cancellationToken = default);

    Task<TicketBoardQuickFilterOptionsDto> GetQuickFilterOptionsAsync(Guid projectId, CancellationToken cancellationToken = default);
}

public class GetTicketBoardColumnInput
{
    public Guid ProjectId { get; set; }

    public Guid WorkflowStatusId { get; set; }

    public string? Keyword { get; set; }

    public string? SavedQuery { get; set; }

    public int SkipCount { get; set; }

    public int MaxResultCount { get; set; } = 20;

    public TicketBoardQuickFilter Filter { get; set; } = new();

    public Guid? SprintId { get; set; }

    public bool BacklogOnly { get; set; }
}

public class TicketBoardColumnResultDto
{
    public long TotalCount { get; set; }

    public List<TicketListDto> Items { get; set; } = [];

    public bool SavedQueryApplied { get; set; }

    public string? QueryErrorCode { get; set; }

    public string? QueryErrorMessage { get; set; }
}

public class TicketBoardSavedQueryCheckDto
{
    public bool SavedQueryApplied { get; set; }

    public string? QueryErrorCode { get; set; }

    public string? QueryErrorMessage { get; set; }
}

public class TicketSwimlaneSourceDto
{
    public Guid TicketId { get; set; }

    public Guid? IssueTypeId { get; set; }

    public TicketIssueTypeLevel? Level { get; set; }

    public Guid? ParentTicketId { get; set; }

    public Guid? AssigneeId { get; set; }

    public TicketPriority Priority { get; set; }

    public string? Title { get; set; }

    public string? Number { get; set; }
}

public class TicketBoardNamedOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class TicketBoardIssueTypeOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public TicketIssueTypeLevel Level { get; set; }
}

public class TicketBoardQuickFilterOptionsDto
{
    public List<TicketBoardNamedOptionDto> Labels { get; set; } = [];

    public List<TicketBoardNamedOptionDto> Epics { get; set; } = [];

    public List<TicketBoardIssueTypeOptionDto> IssueTypes { get; set; } = [];
}
