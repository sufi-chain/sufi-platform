using SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Blazor.Tests;

public class TicketStatusMenuTests
{
    [Fact]
    public void Cancel_stays_in_the_status_menu()
    {
        var moves = TicketStatusMenu.Moves(
        [
            new TicketTransitionOptionDto { Name = "Assign", ToStatusName = "Assigned" },
            new TicketTransitionOptionDto { Name = "Cancel", ToStatusName = "Cancelled" }
        ]);

        Assert.Contains(moves, move => move.Name == "Cancel");
        Assert.Equal(2, moves.Count());
    }
}
