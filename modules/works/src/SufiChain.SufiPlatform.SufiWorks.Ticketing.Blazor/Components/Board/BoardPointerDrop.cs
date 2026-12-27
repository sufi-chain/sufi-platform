namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components.Board;

public readonly record struct BoardPointerDrop(Guid TicketId, Guid StatusId, Guid? BeforeTicketId);
