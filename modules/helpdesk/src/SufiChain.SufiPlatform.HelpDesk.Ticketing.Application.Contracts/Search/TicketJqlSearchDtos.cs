using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public class TicketJqlSearchInput : PagedResultRequestDto
{
    public string? Query { get; set; }
}

public class TicketJqlSuggestInput
{
    public string? Text { get; set; }

    public int Caret { get; set; }
}

public class TicketJqlDiagnosticDto
{
    public string Code { get; set; } = string.Empty;

    public int Position { get; set; }

    public string Message { get; set; } = string.Empty;
}

public class TicketJqlSuggestionDto
{
    public string Insert { get; set; } = string.Empty;

    public int ReplaceFrom { get; set; }

    public int ReplaceTo { get; set; }

    public string Kind { get; set; } = string.Empty;
}

/// <summary>
/// Search result for the advanced-search page and for saved filters, which call
/// <see cref="ITicketJqlSearchAppService.SearchAsync"/> with the stored query text.
/// </summary>
public class TicketJqlSearchResultDto
{
    public long TotalCount { get; set; }

    public List<TicketListDto> Items { get; set; } = [];

    public List<TicketJqlDiagnosticDto> Errors { get; set; } = [];

    public bool IsValid => Errors.Count == 0;
}
