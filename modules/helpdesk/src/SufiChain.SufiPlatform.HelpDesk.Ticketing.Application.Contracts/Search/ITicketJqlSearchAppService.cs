using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public interface ITicketJqlSearchAppService : IApplicationService
{
    Task<TicketJqlSearchResultDto> SearchAsync(TicketJqlSearchInput input);

    Task<TicketJqlSearchResultDto> ValidateAsync(TicketJqlSearchInput input);

    Task<List<TicketJqlSuggestionDto>> SuggestAsync(TicketJqlSuggestInput input);
}
