using SufiChain.SufiPlatform.SufiWorks.LiveChat.Automation;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Sessions;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Integration;

/// <summary>
/// Starts a LiveChat session: creates the Chat-owned session (via Chat APIs) and the
/// LiveChat profile, then dispatches the initial handoff strategy through
/// <see cref="ILiveChatHandoffOrchestrator"/>. LiveChat does NOT subscribe to every
/// <c>ChatSessionCreatedEto</c> — only sessions it explicitly starts become LiveChat
/// profiles, so KB/operator-operator chats are never touched.
/// </summary>
public interface ILiveChatSessionStarter
{
    /// <summary>
    /// Starts a session for a visitor on the given inbox. Resolves the inbox by embed token,
    /// creates the Chat session + LiveChat profile (Waiting), and applies the inbox initial
    /// handoff strategy. Returns the new profile.
    /// </summary>
    Task<LiveChatSessionProfile> StartForVisitorAsync(
        string inboxEmbedToken,
        string? visitorDisplayName,
        bool isAnonymous,
        string? anonymousVisitorId = null,
        string? invitationToken = null,
        LiveChatCrmInvitationContextDto? visitorContactContext = null,
        string? visitorCulture = null,
        bool forceWaitingHandoff = false,
        LiveChatSessionIntakeLink? intake = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Intake already saved as a SufiForms record. The starter stamps it on the chat
/// session before the first AI or operator handoff.
/// </summary>
public sealed class LiveChatSessionIntakeLink
{
    public Guid FormRecordId { get; init; }

    public string? Language { get; init; }

    public string AnswersJson { get; init; } = "{}";
}
