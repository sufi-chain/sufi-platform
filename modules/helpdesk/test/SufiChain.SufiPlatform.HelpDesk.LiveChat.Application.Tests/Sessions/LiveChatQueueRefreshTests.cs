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
    }

    [Fact]
    public void WaitChip_ShowsCurrentWaitingSeconds()
    {
        LiveChatQueueRefresh.FormatWait(7).ShouldBe("7s");
        LiveChatQueueRefresh.FormatWait(360).ShouldBe("6m");
    }

    private static LiveChatQueueListDto Item(Guid id, int seconds, bool warning) => new()
    {
        Id = id,
        WaitingSeconds = seconds,
        IsAwaitingWarning = warning
    };
}
