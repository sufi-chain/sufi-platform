using Microsoft.AspNetCore.SignalR.Client;
using SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Services;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Public.Tests;

public class ChatHubFallbackPollTests
{
    [Theory]
    [InlineData(false, HubConnectionState.Connected, false)]
    [InlineData(true, HubConnectionState.Connected, true)]
    [InlineData(true, HubConnectionState.Reconnecting, false)]
    [InlineData(true, HubConnectionState.Disconnected, false)]
    [InlineData(false, HubConnectionState.Reconnecting, false)]
    public void Poll_pauses_only_while_the_joined_connection_is_up(
        bool groupJoined,
        HubConnectionState state,
        bool shouldSkip)
    {
        Assert.Equal(shouldSkip, ChatHubFallbackPoll.ShouldSkip(groupJoined, state));
    }
}
