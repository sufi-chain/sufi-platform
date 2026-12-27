using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;

public class OperatorPresenceDto : EntityDto<Guid>
{
    public Guid? TenantId { get; set; }
    public Guid OperatorUserId { get; set; }
    public LiveChatOperatorPresenceStatus Status { get; set; }
    /// <summary>Effective status treating a stale heartbeat as Offline.</summary>
    public LiveChatOperatorPresenceStatus EffectiveStatus { get; set; }
    public DateTime LastHeartbeatAt { get; set; }
}

public class SetPresenceInput
{
    public LiveChatOperatorPresenceStatus Status { get; set; }
}
