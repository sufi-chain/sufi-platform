using Microsoft.AspNetCore.SignalR.Client;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

/// <summary>
/// Decides when a live-chat console should skip its HTTP fallback poll.
/// Group membership only exists while the hub connection is <see cref="HubConnectionState.Connected"/>.
/// During reconnect the server has already dropped the groups, so the poll must keep running.
/// </summary>
public static class ChatHubFallbackPoll
{
    public static bool ShouldSkip(bool groupJoined, HubConnectionState connectionState) =>
        groupJoined && connectionState == HubConnectionState.Connected;
}
