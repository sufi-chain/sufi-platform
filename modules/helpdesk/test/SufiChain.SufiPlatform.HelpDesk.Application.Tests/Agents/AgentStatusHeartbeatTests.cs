using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Agents;

public class AgentStatusHeartbeatTests
{
    [Fact]
    public void Heartbeat_does_not_turn_an_offline_agent_online()
    {
        var status = new AgentStatus(Guid.NewGuid(), Guid.NewGuid(), null);
        status.Status.ShouldBe(AgentPresenceStatus.Offline);

        status.Heartbeat(DateTime.UtcNow);

        status.Status.ShouldBe(AgentPresenceStatus.Offline);
    }
}
