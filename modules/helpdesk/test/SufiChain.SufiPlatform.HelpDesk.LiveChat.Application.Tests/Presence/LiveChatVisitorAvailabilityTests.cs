using SufiChain.SufiPlatform.HelpDesk.LiveChat.Presence;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Presence;

public class LiveChatVisitorAvailabilityTests
{
    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(false, false, true, true)]
    [InlineData(false, true, false, true)]
    [InlineData(true, false, true, true)]
    [InlineData(true, true, false, true)]
    public void VisitorChat_OnlineBadge_And_OfflineNote_AreMutuallyExclusive(
        bool genuineAiTurn,
        bool teamIsOnline,
        bool teamIsOffline,
        bool hasResolvedAgent)
    {
        var availability = LiveChatVisitorAvailability.Decide(
            genuineAiTurn,
            teamIsOnline,
            teamIsOffline,
            hasResolvedAgent);
        (availability.OnlineBadge && availability.OfflineNote).ShouldBeFalse();
    }

    [Fact]
    public void VisitorChat_OfflineFallback_DoesNotShowGreenOnlineBadge()
    {
        var availability = LiveChatVisitorAvailability.Decide(
            genuineAiTurn: false,
            teamIsOnline: false,
            teamIsOffline: true,
            hasResolvedAgent: true);
        availability.OnlineBadge.ShouldBeFalse();
        availability.OfflineNote.ShouldBeTrue();
    }

    [Fact]
    public void VisitorChat_OperatorOnline_NoOfflineNote()
    {
        var availability = LiveChatVisitorAvailability.Decide(
            genuineAiTurn: false,
            teamIsOnline: true,
            teamIsOffline: false,
            hasResolvedAgent: true);
        availability.OnlineBadge.ShouldBeTrue();
        availability.OfflineNote.ShouldBeFalse();
    }
}
