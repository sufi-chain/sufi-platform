using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketBoardDropTests
{
    [Fact]
    public void Drop_index_and_keyboard_nudge_name_the_neighbor()
    {
        var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        TicketBoardDrop.At(ids, 0).ShouldBe(new TicketBoardDropTarget(TicketBoardRankPlace.Before, ids[0]));
        TicketBoardDrop.At(ids, 3).ShouldBe(new TicketBoardDropTarget(TicketBoardRankPlace.End, null));
        TicketBoardDrop.At([], 0).Place.ShouldBe(TicketBoardRankPlace.End);

        TicketBoardDrop.Nudge(ids, 1, direction: -1).BeforeTicketId.ShouldBe(ids[0]);
        TicketBoardDrop.Nudge(ids, 0, direction: 1).BeforeTicketId.ShouldBe(ids[2]);
        TicketBoardDrop.Nudge(ids, 2, direction: 1).Place.ShouldBe(TicketBoardRankPlace.End);
    }
}
