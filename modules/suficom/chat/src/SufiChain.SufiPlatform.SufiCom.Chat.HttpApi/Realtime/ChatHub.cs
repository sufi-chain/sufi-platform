using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Volo.Abp;
using Volo.Abp.AspNetCore.SignalR;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

// The host maps this hub at /signalr-hubs/chat. ABP would map the same path again.
[DisableAutoHubMap]
[AllowAnonymous]
public class ChatHub : Hub<IChatHubClient>
{
    protected IChatRealtimeAccessChecker AccessChecker { get; }

    protected ICurrentUser CurrentUser { get; }

    public ChatHub(IChatRealtimeAccessChecker accessChecker, ICurrentUser currentUser)
    {
        AccessChecker = accessChecker;
        CurrentUser = currentUser;
    }

    public virtual Task JoinHooshvareTurnGroupAsync(Guid turnId)
        => Groups.AddToGroupAsync(Context.ConnectionId, GetHooshvareTurnGroup(turnId));

    public virtual Task LeaveHooshvareTurnGroupAsync(Guid turnId)
        => Groups.RemoveFromGroupAsync(Context.ConnectionId, GetHooshvareTurnGroup(turnId));

    private string GetHooshvareTurnGroup(Guid turnId)
    {
        // The hub filter establishes ICurrentUser from the validated principal/ticket.
        // Never accept an owner or tenant supplied by the caller.
        if (turnId == Guid.Empty || !CurrentUser.IsAuthenticated || CurrentUser.Id is not Guid userId || userId == Guid.Empty)
            throw new BusinessException(ChatClientError.HubTurnAccessRequired);

        return ChatRealtimeGroups.HooshvareTurn(turnId, userId, CurrentUser.TenantId);
    }

    public virtual async Task JoinSessionGroupAsync(Guid sessionId, string? anonymousVisitorId = null)
    {
        if (!await AccessChecker.CanJoinSessionAsync(sessionId, anonymousVisitorId))
        {
            throw new BusinessException(ChatClientError.HubSessionAccessDenied);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, ChatRealtimeGroups.Session(sessionId));
    }

    public virtual Task LeaveSessionGroupAsync(Guid sessionId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, ChatRealtimeGroups.Session(sessionId));
    }

    /// <summary>
    /// Joins the operator-only twin of the session group, which receives internal notes (sufi-chain#548).
    /// Gated the same way as <see cref="JoinOperatorsAsync"/>: the visitor widget can never reach it, so an
    /// internal note cannot be pushed to a visitor circuit.
    /// </summary>
    public virtual async Task JoinOperatorSessionGroupAsync(Guid sessionId)
    {
        if (sessionId == Guid.Empty)
        {
            throw new BusinessException(ChatClientError.HubSessionAccessDenied);
        }

        if (!await AccessChecker.CanActAsOperatorAsync())
        {
            throw new BusinessException(ChatClientError.HubOperatorAccessDenied);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, ChatRealtimeGroups.OperatorSession(sessionId));
    }

    public virtual Task LeaveOperatorSessionGroupAsync(Guid sessionId)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, ChatRealtimeGroups.OperatorSession(sessionId));
    }

    /// <summary>
    /// Joins the operator-wide group that receives livechat queue change
    /// notifications. Gated via <see cref="IChatRealtimeAccessChecker.CanActAsOperatorAsync"/>
    /// (ABP <c>ICurrentUser</c> / permissions), not raw <c>Context.User</c>.
    /// </summary>
    public virtual async Task JoinOperatorsAsync()
    {
        if (!await AccessChecker.CanActAsOperatorAsync())
        {
            throw new BusinessException(ChatClientError.HubOperatorAccessDenied);
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, ChatRealtimeGroups.Operators());
    }

    public virtual Task LeaveOperatorsAsync()
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, ChatRealtimeGroups.Operators());
    }

    /// <summary>
    /// Tells the visitor session that an operator is drafting. Operators only.
    /// The notice is not stored and is not an internal note.
    /// Requires the same session membership gate as <see cref="JoinSessionGroupAsync"/>
    /// so typing cannot be sent into a session the caller cannot join.
    /// </summary>
    public virtual async Task NotifyTypingAsync(Guid sessionId, bool isTyping)
    {
        if (sessionId == Guid.Empty || !await AccessChecker.CanActAsOperatorAsync())
        {
            throw new BusinessException(ChatClientError.HubOperatorAccessDenied);
        }

        if (!await AccessChecker.CanJoinSessionAsync(sessionId))
        {
            throw new BusinessException(ChatClientError.HubSessionAccessDenied);
        }

        await Clients.Group(ChatRealtimeGroups.Session(sessionId)).TypingChanged(new ChatTypingDto
        {
            SessionId = sessionId,
            IsTyping = isTyping
        });
    }

    /// <summary>
    /// Tells operators that a visitor is drafting. Anonymous visitors must be participants
    /// of the session (same membership gate as <see cref="JoinSessionGroupAsync"/>).
    /// Broadcasts to the operator session group and the operators-wide group.
    /// </summary>
    public virtual async Task NotifyVisitorTypingAsync(
        Guid sessionId,
        bool isTyping,
        string? anonymousVisitorId = null)
    {
        if (sessionId == Guid.Empty)
        {
            throw new BusinessException(ChatClientError.HubSessionAccessDenied);
        }

        if (!await AccessChecker.CanJoinSessionAsync(sessionId, anonymousVisitorId))
        {
            throw new BusinessException(ChatClientError.HubSessionAccessDenied);
        }

        // Operators already have NotifyTypingAsync; this path is for visitors / participants.
        if (await AccessChecker.CanActAsOperatorAsync())
        {
            throw new BusinessException(ChatClientError.HubSessionAccessDenied);
        }

        var notice = new ChatTypingDto
        {
            SessionId = sessionId,
            IsTyping = isTyping
        };
        await Clients.Group(ChatRealtimeGroups.OperatorSession(sessionId)).VisitorTypingChanged(notice);
        await Clients.Group(ChatRealtimeGroups.Operators()).VisitorTypingChanged(notice);
    }
}
