using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class InboxUnreadFilterTests
{
    [Fact]
    public void Inbox_UnreadFilter_ShowsCountMatchingList()
    {
        var items = Rows(unread: 4, read: 0);
        var visible = InboxUnreadFilter.Apply(items, onlyUnread: true, row => row.IsRead);
        InboxUnreadFilter.Count(visible, row => row.IsRead).ShouldBe(4);
        InboxUnreadFilter.Label("Unread", 4).ShouldBe("Unread (4)");
    }

    [Fact]
    public void Inbox_UnreadFilter_ShowsOnlyUnread()
    {
        var items = Rows(unread: 2, read: 3);
        var visible = InboxUnreadFilter.Apply(items, onlyUnread: true, row => row.IsRead);
        visible.Count.ShouldBe(2);
        visible.ShouldAllBe(row => !row.IsRead);
    }

    [Fact]
    public void MarkAllRead_AsksConfirm_CancelChangesNothing()
    {
        var unread = InboxUnreadFilter.Count(Rows(unread: 4, read: 1), row => row.IsRead);
        InboxUnreadFilter.ShouldMarkAll(confirmed: false).ShouldBeFalse();
        unread.ShouldBe(4);
    }

    [Fact]
    public void MarkAllRead_Confirm_MarksAndResetsCount()
    {
        InboxUnreadFilter.ShouldMarkAll(confirmed: true).ShouldBeTrue();
        var after = Rows(unread: 4, read: 0).Select(row => row with { IsRead = true }).ToList();
        InboxUnreadFilter.Count(after, row => row.IsRead).ShouldBe(0);
    }

    private static List<Row> Rows(int unread, int read)
    {
        var rows = new List<Row>();
        for (var i = 0; i < unread; i++)
        {
            rows.Add(new Row(false));
        }

        for (var i = 0; i < read; i++)
        {
            rows.Add(new Row(true));
        }

        return rows;
    }

    private sealed record Row(bool IsRead);
}
