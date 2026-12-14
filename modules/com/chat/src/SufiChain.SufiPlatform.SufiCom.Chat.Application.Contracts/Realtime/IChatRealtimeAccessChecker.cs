namespace SufiChain.SufiPlatform.SufiCom.Chat.Realtime;

public interface IChatRealtimeAccessChecker
{
    Task<bool> CanJoinSessionAsync(Guid sessionId, string? anonymousVisitorId = null);

    /// <summary>
    /// Whether the ambient ABP <c>ICurrentUser</c> may join the operator-wide realtime group.
    /// Must not rely on raw SignalR <c>HubCallerContext.User</c> — Blazor Server loopback
    /// connections are often anonymous there even when the circuit user is authenticated.
    /// </summary>
    Task<bool> CanActAsOperatorAsync();
}
