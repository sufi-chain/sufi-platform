using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.Board;

public partial class TicketBoardCard
{
    [Parameter] public TicketBoardCardModelDto Card { get; set; } = new();

    [Parameter] public TicketBoardCardLayoutDto? Layout { get; set; }
}
