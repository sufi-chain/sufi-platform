using SufiChain.SufiPlatform.HelpDesk.LiveChat;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

public class LiveChatQueueRefreshTests
{
    [Fact]
    public void RefreshQueuesQuiet_SameIds_RerendersWhenWaitingSecondsOrWarningChanges()
    {
        var id = Guid.NewGuid();
        var current = new[] { Item(id, 7, false) };
        LiveChatQueueRefresh.WaitChanged(current, new[] { Item(id, 7, false) }).ShouldBeFalse();
        LiveChatQueueRefresh.WaitChanged(current, new[] { Item(id, 360, true) }).ShouldBeTrue();
    }

    [Fact]
    public void WaitingRow_AfterDefaultWarnMinutes_GetsWarningClass()
    {
        LiveChatQueueRefresh.IsWarning(LiveChatConsts.DefaultQueueWaitWarnMinutes * 60).ShouldBeTrue();
        LiveChatQueueRefresh.IsWarning(LiveChatConsts.DefaultQueueWaitWarnMinutes * 60 - 1).ShouldBeFalse();
        LiveChatQueueRefresh.ItemClass(selected: false, warning: true)
            .ShouldContain("livechat-queue-item--warning");
        var now = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
        LiveChatQueueRefresh.IsAbandoned(now.AddMinutes(-30), now, 30).ShouldBeTrue();
        LiveChatQueueRefresh.IsAbandoned(now.AddMinutes(-29), now, 30).ShouldBeFalse();
        LiveChatQueueRefresh.IsAbandoned(now.AddDays(-49), now, 0).ShouldBeFalse();
    }

    [Fact]
    public void WaitChip_ShowsCurrentWaitingSeconds()
    {
        LiveChatQueueRefresh.FormatWait(7).ShouldBe("7s");
        LiveChatQueueRefresh.FormatWait(360).ShouldBe("6m");
        LiveChatQueueRefresh.FormatWait(3_600 + 120).ShouldBe("1h 2m");
        LiveChatQueueRefresh.FormatWait(70_580 * 60).ShouldBe("49d 20m");
        LiveChatQueueRefresh.FormatWait(49 * 86_400).ShouldBe("49d");
    }

    [Fact]
    public void ElapsedSeconds_TreatsUnspecifiedAsUtc_AndLocalAsAnInstant()
    {
        var queued = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Unspecified);
        var now = new DateTime(2026, 12, 14, 10, 6, 0, DateTimeKind.Utc);
        LiveChatWait.ElapsedSeconds(queued, now).ShouldBe(360);

        var localQueued = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Local);
        var utcNow = localQueued.ToUniversalTime().AddMinutes(6);
        LiveChatWait.ElapsedSeconds(localQueued, utcNow).ShouldBe(360);
    }

    private static LiveChatQueueListDto Item(Guid id, int seconds, bool warning) => new()
    {
        Id = id,
        WaitingSeconds = seconds,
        IsAwaitingWarning = warning
    };
}
