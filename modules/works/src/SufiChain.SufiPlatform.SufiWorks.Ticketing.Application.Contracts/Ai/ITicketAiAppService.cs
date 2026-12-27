using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

public interface ITicketAiAppService : IApplicationService
{
    /// <summary>
    /// Resolves Suggest Reply, Triage, and KB draft against the ticket project's Ticketing workspace purpose.
    /// </summary>
    Task<TicketAiAvailabilityDto> GetAvailabilityAsync(Guid ticketId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Feature and default AgentReply key only. Ticket UI uses <see cref="GetAvailabilityAsync"/>.
    /// </summary>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);

    Task<TicketAiSuggestionDto> SuggestReplyAsync(Guid ticketId, CancellationToken cancellationToken = default);

    Task<TicketAiSummaryDto> SummarizeAsync(Guid ticketId, CancellationToken cancellationToken = default);

    Task<TicketAiTriageDto> TriageAsync(Guid ticketId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Board card action. Drafts an assignee and label suggestion. Does not assign or label the ticket.
    /// Uses the same permission, feature, and hooshvare send path as triage.
    /// </summary>
    Task<TicketAiTextDto> SuggestAssigneeAndLabelsAsync(Guid ticketId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Board card action. Drafts a public reply through the same path as <see cref="SuggestReplyAsync"/>.
    /// </summary>
    Task<TicketAiSuggestionDto> DraftReplyAsync(Guid ticketId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Board card action. Returns suggested subtask titles. Does not create tickets.
    /// </summary>
    Task<TicketAiSubtaskSplitDto> SplitIntoSubtasksAsync(Guid ticketId, CancellationToken cancellationToken = default);
}
