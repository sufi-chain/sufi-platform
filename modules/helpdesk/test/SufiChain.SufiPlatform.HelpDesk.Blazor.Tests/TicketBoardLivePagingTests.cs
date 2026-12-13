using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketBoardLivePagingTests
{
    [Fact]
    public void A_rank_jump_out_of_the_window_does_not_skip_the_card_that_slides_up()
    {
        var status = Guid.NewGuid();
        var a = Row(status, "a");
        var b = Row(status, "b");
        var c = Row(status, "c");
        var column = Column(status, 5, a, b, c);
        column.ServerSkip = 3;
        var jumped = Row(status, "z", c.Id);

        var visible = TicketBoardLivePlacement.Apply([column], c.Id, jumped, status, dropUnloaded: false, isNew: false);
        TicketBoardLivePaging.RememberPrefix(column);

        visible.ShouldBeFalse();
        column.Tickets.Select(item => item.Id).ShouldBe([a.Id, b.Id]);
        column.ServerSkip.ShouldBe(2);

        var d = Row(status, "d");
        var e = Row(status, "e");
        TicketBoardLivePaging.AppendPage(column, [d, e]);
        column.Tickets.Select(item => item.Id).ShouldBe([a.Id, b.Id, d.Id, e.Id]);
        column.ServerSkip.ShouldBe(4);

        TicketBoardLivePaging.AppendPage(column, [jumped]);
        column.Tickets.Select(item => item.Id).ShouldBe([a.Id, b.Id, d.Id, e.Id, c.Id]);
        column.ServerSkip.ShouldBe(5);
    }

    [Fact]
    public void A_rank_jump_into_the_window_advances_the_next_page_past_the_new_prefix()
    {
        var status = Guid.NewGuid();
        var a = Row(status, "a");
        var b = Row(status, "b");
        var column = Column(status, 5, a, b);
        column.ServerSkip = 2;
        var d = Row(status, "ab");

        var visible = TicketBoardLivePlacement.Apply([column], d.Id, d, status, dropUnloaded: false, isNew: false);
        TicketBoardLivePaging.RememberPrefix(column);

        visible.ShouldBeTrue();
        column.Tickets.Select(item => item.Id).ShouldBe([a.Id, d.Id, b.Id]);
        column.ServerSkip.ShouldBe(3);

        var c = Row(status, "c");
        var e = Row(status, "e");
        var added = TicketBoardLivePaging.AppendPage(column, [c, e]);

        added.ShouldBe(2);
        column.Tickets.Select(item => item.Id).ShouldBe([a.Id, d.Id, b.Id, c.Id, e.Id]);
        column.ServerSkip.ShouldBe(5);
    }

    [Fact]
    public void An_overlapping_page_does_not_skip_the_next_unseen_card()
    {
        var status = Guid.NewGuid();
        var a = Row(status, "a");
        var b = Row(status, "b");
        var c = Row(status, "c");
        var column = Column(status, 4, a, b, c);
        column.ServerSkip = 5;

        var added = TicketBoardLivePaging.AppendPage(column, [b, c]);

        added.ShouldBe(0);
        column.ServerSkip.ShouldBe(3);
        var d = Row(status, "d");
        TicketBoardLivePaging.AppendPage(column, [d]);
        column.Tickets.Select(item => item.Id).ShouldBe([a.Id, b.Id, c.Id, d.Id]);
        column.ServerSkip.ShouldBe(4);
    }

    private static LiveColumn Column(Guid status, long total, params TicketListDto[] tickets)
    {
        var column = new LiveColumn { StatusId = status, TotalCount = total };
        column.Tickets.AddRange(tickets);
        return column;
    }

    private static TicketListDto Row(Guid status, string rank, Guid? id = null) => new()
    {
        Id = id ?? Guid.NewGuid(),
        WorkflowStatusId = status,
        BoardRank = rank,
        Number = rank,
        Subject = rank
    };

    private sealed class LiveColumn : ITicketBoardLiveColumn
    {
        public Guid StatusId { get; init; }

        public long TotalCount { get; set; }

        public int ServerSkip { get; set; }

        public List<TicketListDto> Tickets { get; } = [];
    }
}
