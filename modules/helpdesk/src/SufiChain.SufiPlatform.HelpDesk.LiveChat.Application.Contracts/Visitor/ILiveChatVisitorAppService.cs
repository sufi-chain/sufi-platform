using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Visitor;

/// <summary>
/// Public visitor surface — the ONLY API the browser widget/page calls. Resolves the inbox
/// by embed token, starts a session, proxies visitor messages server-side through Chat (so
/// no Chat credentials/APIs surface to the client), and polls the transcript. Never exposes
/// workspace names, embed tokens (beyond the one presented), API keys, or operator ids.
/// </summary>
public interface ILiveChatVisitorAppService : IApplicationService
{
    /// <summary>Resolve the inbox from the embed token for the widget shell (no session yet).</summary>
    Task<LiveChatVisitorInboxDto> ResolveInboxAsync(string embedToken);

    /// <summary>Create/upsert CRM contact from the pre-chat form (anonymous).</summary>
    Task<LiveChatVisitorContactDto> SubmitVisitorContactAsync(SubmitVisitorContactInput input);

    /// <summary>
    /// Next form-driven intake question for this inbox. The server checks every answer.
    /// An inbox with intake off returns a completed empty step.
    /// </summary>
    Task<LiveChatIntakeProgressDto> GetIntakeProgressAsync(LiveChatIntakeProgressInput input);

    /// <summary>Start a visitor session (creates the Chat session + LiveChat profile + initial handoff).</summary>
    Task<LiveChatVisitorSessionDto> StartSessionAsync(StartVisitorSessionInput input);

    /// <summary>Proxy a visitor message to Chat (visitor never calls Chat directly).</summary>
    /// <returns>The persisted visitor-facing message so the UI can append without waiting for poll.</returns>
    Task<LiveChatVisitorMessageDto> SendVisitorMessageAsync(SendVisitorMessageInput input);

    /// <summary>
    /// The visitor asked for a person. Uses the same embed binding as the rest of this API.
    /// An AI session moves to the operator queue. The model is not called.
    /// </summary>
    Task RequestHumanAsync(RequestHumanInput input);

    /// <summary>
    /// Poll the visitor-facing transcript (no internal messages), handoff mode, and agent presence.
    /// Anonymous callers must present the visitor token stored with their chat participant.
    /// The chat session id is not that token. Authenticated owners are bound by their user id.
    /// An agent with <c>SufiHelpDesk.LiveChat.ViewTranscripts</c> in the same tenant may also read.
    /// </summary>
    Task<LiveChatVisitorTranscriptDto> GetVisitorTranscriptAsync(Guid chatSessionId, string? visitorToken = null);

    /// <summary>
    /// Stores a 1–5 rating and optional comment on a closed session the caller owns.
    /// Anonymous callers must present the visitor token. A missing token or another session is rejected.
    /// </summary>
    Task SubmitPostCloseRatingAsync(SubmitVisitorRatingInput input);
}
