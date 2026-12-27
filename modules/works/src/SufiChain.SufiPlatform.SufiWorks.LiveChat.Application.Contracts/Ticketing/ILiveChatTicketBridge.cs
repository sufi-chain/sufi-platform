namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ticketing;

/// <summary>
/// Thin local abstraction over ticket creation, so LiveChat does NOT hard-depend on the
/// Ticketing module. The host registers a real implementation that calls Ticketing
/// (<c>ITicketAppService.CreateTicketFromChatAsync</c>) when M2 is present; the default
/// <c>NullLiveChatTicketBridge</c> returns <c>IsAvailable = false</c> (Phase 10.3 graceful
/// degradation). LiveChat never references Ticketing types directly.
/// </summary>
public interface ILiveChatTicketBridge
{
    /// <summary>True when a ticketing backend is installed.</summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Creates a ticket linked to the chat session identified by
    /// <paramref name="request"/>. Implementations gather the transcript summary and
    /// visitor identity, set the ticket's primary chat session + conversation link, and
    /// return a reduced result. Returns <c>IsAvailable = false</c> when Ticketing is absent.
    /// </summary>
    Task<CreatedTicketFromChatResult> CreateFromChatAsync(
        CreateTicketFromChatRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Resolved context the LiveChat app service hands to the bridge: everything needed to
/// build a ticket without exposing LiveChat aggregates to the host.
/// </summary>
public sealed class CreateTicketFromChatRequest
{
    public required Guid SessionProfileId { get; init; }
    public required Guid ChatSessionId { get; init; }
    public required Guid ProjectId { get; init; }
    public Guid? TenantId { get; init; }
    public string? VisitorDisplayName { get; init; }
    public bool IsAnonymous { get; init; }
    public string? Subject { get; init; }
    public string? Notes { get; init; }
    public Guid? CategoryId { get; init; }
    public Guid? RequesterUserId { get; init; }
    /// <summary>Completed ticket-intake draft already bound to <see cref="ChatSessionId"/>.</summary>
    public Guid? IntakeDraftId { get; init; }
    /// <summary>Plain-text transcript summary (e.g. first N messages) gathered by the app service.</summary>
    public string? TranscriptSummary { get; init; }
}
