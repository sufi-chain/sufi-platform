using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Presence;

public class OperatorPresenceHeartbeatTests
{
    [Fact]
    public void Heartbeat_does_not_turn_an_offline_operator_online()
    {
        var presence = new OperatorPresence(Guid.NewGuid(), Guid.NewGuid(), tenantId: null);
        var at = new DateTime(2026, 11, 19, 12, 0, 0, DateTimeKind.Utc);
        presence.SetStatus(LiveChatOperatorPresenceStatus.Offline, at);

        presence.Heartbeat(at.AddMinutes(1));

        presence.Status.ShouldBe(LiveChatOperatorPresenceStatus.Offline);
        presence.EffectiveStatus(at.AddMinutes(1)).ShouldBe(LiveChatOperatorPresenceStatus.Offline);
    }

    [Fact]
    public void Heartbeat_keeps_away_and_online()
    {
        var away = new OperatorPresence(Guid.NewGuid(), Guid.NewGuid(), tenantId: null);
        var at = new DateTime(2026, 11, 19, 12, 0, 0, DateTimeKind.Utc);
        away.SetStatus(LiveChatOperatorPresenceStatus.Away, at);
        away.Heartbeat(at.AddSeconds(30));
        away.Status.ShouldBe(LiveChatOperatorPresenceStatus.Away);

        var online = new OperatorPresence(Guid.NewGuid(), Guid.NewGuid(), tenantId: null);
        online.SetStatus(LiveChatOperatorPresenceStatus.Online, at);
        online.Heartbeat(at.AddSeconds(30));
        online.Status.ShouldBe(LiveChatOperatorPresenceStatus.Online);
    }
}
