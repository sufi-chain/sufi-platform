using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardModelTests
{
    [Fact]
    public void Model_maps_many_boards_per_project_and_the_rank_index()
    {
        using var context = new TicketingDbContext(new DbContextOptionsBuilder<TicketingDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=unused;TrustServerCertificate=True")
            .Options);

        var board = context.Model.FindEntityType(typeof(TicketBoard));
        board.ShouldNotBeNull();
        var oneDefault = board!.GetIndexes().Single(index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(TicketBoard.IsDefault)));
        oneDefault.GetFilter().ShouldBe("[IsDefault] = 1 AND [IsDeleted] = 0");
        oneDefault.Properties.Select(property => property.Name).ShouldBe(new[]
        {
            nameof(TicketBoard.TenantId),
            nameof(TicketBoard.ProjectId),
            nameof(TicketBoard.IsDefault)
        });

        var ticket = context.Model.FindEntityType(typeof(Tickets.Ticket));
        ticket!.GetIndexes().ShouldContain(index =>
            index.Properties.Select(property => property.Name).SequenceEqual(new[]
            {
                nameof(Tickets.Ticket.TenantId),
                nameof(Tickets.Ticket.ProjectId),
                nameof(Tickets.Ticket.WorkflowStatusId),
                nameof(Tickets.Ticket.BoardRank)
            }));

        var mapped = context.Model.FindEntityType(typeof(TicketBoard))!;
        mapped.FindProperty(nameof(TicketBoard.Query)).ShouldNotBeNull();
        var kind = mapped.FindProperty(nameof(TicketBoard.Kind));
        kind.ShouldNotBeNull();
        kind!.GetDefaultValue().ShouldBe(TicketBoardKind.Kanban);
        var column = context.Model.FindEntityType(typeof(TicketBoardColumn));
        column!.FindProperty(nameof(TicketBoardColumn.WipMode))!.GetDefaultValue().ShouldBe(TicketBoardWipMode.Warn);
    }
}
