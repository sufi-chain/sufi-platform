using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Components.Board;

public partial class TicketBoardCard
{
    [Parameter] public TicketBoardCardModelDto Card { get; set; } = new();

    [Parameter] public TicketBoardCardLayoutDto? Layout { get; set; }
}
