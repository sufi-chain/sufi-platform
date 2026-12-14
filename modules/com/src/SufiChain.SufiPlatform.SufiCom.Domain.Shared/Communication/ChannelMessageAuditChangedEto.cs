using SufiChain.SufiPlatform.EventBus;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.SufiCom.Communication;

/// <summary>
/// Published when a channel message audit row is created or changes state.
/// Used to increment daily dashboard statistics (local bus today).
/// </summary>
[Serializable]
[EventName("SufiCom.Communication.ChannelMessageAuditChanged")]
public class ChannelMessageAuditChangedEto : SufiIntegrationEto
{
    public Guid AuditId { get; set; }

    public Guid NotificationId { get; set; }

    public NotificationChannels Channel { get; set; }

    public ChannelMessageAuditState? PreviousState { get; set; }

    public ChannelMessageAuditState NewState { get; set; }

    public DateTime StatDate { get; set; }
}
