using SufiChain.SufiPlatform.Application.Services;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;

/// <summary>
/// Operator presence: set status / heartbeat for the current user. Reuses the Ticketing
/// AgentStatus pattern (heartbeat-driven effective status) without coupling modules.
/// </summary>
public interface ILiveChatPresenceAppService : IApplicationService
{
    Task<OperatorPresenceDto> SetStatusAsync(SetPresenceInput input);
    Task<OperatorPresenceDto> HeartbeatAsync();
    Task<OperatorPresenceDto> GetMyStatusAsync();
}
