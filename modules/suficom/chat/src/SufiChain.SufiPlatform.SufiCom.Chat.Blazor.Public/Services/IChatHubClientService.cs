using Microsoft.AspNetCore.SignalR.Client;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Realtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Usage;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

/// <summary>
/// Client-side SignalR connection to the chat hub.
/// </summary>
public interface IChatHubClientService : IAsyncDisposable
{
    HubConnectionState ConnectionState { get; }

    event Func<ChatMessageDto, Task>? MessageReceived;

    event Func<ChatSessionDto, Task>? SessionUpdated;

    event Func<ChatUsageCheckResultDto, Task>? UsageLimitExceeded;

    /// <summary>
    /// Ephemeral assistant-turn progress (RAG / MCP tool status).
    /// </summary>
    event Func<ChatAssistantProgressDto, Task>? AssistantProgress;

    /// <summary>
    /// Fired on the operators group when the livechat queue membership changes.
    /// </summary>
    event Func<Task>? QueueChanged;

    /// <summary>Ephemeral operator typing notice for the joined session.</summary>
    event Func<ChatTypingDto, Task>? TypingChanged;

    /// <summary>Ephemeral visitor typing notice for operator consoles.</summary>
    event Func<ChatTypingDto, Task>? VisitorTypingChanged;

    /// <summary>
    /// Fired after the hub connection is lost (including before automatic reconnect).
    /// Subscribers should treat operator/session group membership as cleared.
    /// </summary>
    event Func<Exception?, Task>? ConnectionClosed;

    /// <summary>
    /// Fired after automatic reconnect succeeds. Subscribers must re-join groups.
    /// </summary>
    event Func<string?, Task>? Reconnected;

    Task EnsureConnectedAsync(CancellationToken cancellationToken = default);

    Task JoinHooshvareTurnAsync(Guid turnId, CancellationToken cancellationToken = default);

    Task LeaveHooshvareTurnAsync(Guid turnId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Joins the session group. Returns false when the hub refuses the join.
    /// A false result must not be treated as an active subscription.
    /// </summary>
    Task<bool> JoinSessionAsync(Guid sessionId, string? anonymousVisitorId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Leaves the session group and the operator-only twin of it.
    /// </summary>
    Task LeaveSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// sufi-chain#548: joins the operator-only twin of a session group, which receives internal notes.
    /// The hub refuses it unless the connection passed the operator guard; the call is best-effort and a
    /// refusal is logged rather than thrown.
    /// </summary>
    Task JoinOperatorSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);

    Task LeaveOperatorSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Joins the operator-wide group that receives livechat queue change notifications.
    /// </summary>
    Task JoinOperatorsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Leaves the operator-wide group.
    /// </summary>
    Task LeaveOperatorsAsync(CancellationToken cancellationToken = default);

    /// <summary>Tells the visitor session that the operator is drafting a public reply.</summary>
    Task NotifyTypingAsync(Guid sessionId, bool isTyping, CancellationToken cancellationToken = default);

    /// <summary>Tells operators that the visitor is drafting in the public session.</summary>
    Task NotifyVisitorTypingAsync(
        Guid sessionId,
        bool isTyping,
        string? anonymousVisitorId = null,
        CancellationToken cancellationToken = default);
}
