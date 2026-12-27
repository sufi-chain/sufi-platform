using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

public interface ITicketKbDraftAppService : IApplicationService
{
    /// <summary>
    /// AI-drafts KB article markdown from a resolved/closed ticket thread.
    /// Does not create a KB article synchronously — publishes <c>TicketKbDraftReadyEto</c> for downstream handling.
    /// </summary>
    Task<KbDraftFromTicketDto> CreateKbDraftFromTicketAsync(CreateKbDraftFromTicketInput input, CancellationToken cancellationToken = default);
}
