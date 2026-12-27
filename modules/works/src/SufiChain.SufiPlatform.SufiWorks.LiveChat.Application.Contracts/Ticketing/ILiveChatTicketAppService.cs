using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Ticketing;

/// <summary>
/// Create-ticket-from-chat action for the operator console. Delegates the actual ticket
/// creation to <see cref="ILiveChatTicketBridge"/> (host wires Ticketing when present;
/// otherwise a graceful stub). Gathers the transcript summary + visitor identity so the
/// operator console shows a usable ticket without leaving the chat.
/// </summary>
public interface ILiveChatTicketAppService : IApplicationService
{
    /// <summary>Create a ticket from a LiveChat session (sets primary chat session + conversation link).</summary>
    Task<CreatedTicketFromChatResult> CreateFromChatAsync(CreateTicketFromChatInput input);

    /// <summary>Whether a ticketing backend is installed (drives the toolbar button enabled state).</summary>
    Task<bool> IsTicketingAvailableAsync();
}
