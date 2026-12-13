using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sprints;

public class TicketSprintModelTests
{
    [Fact]
    public void Ef_model_stores_sprints_scope_changes_and_ticket_estimates()
    {
        var options = new DbContextOptionsBuilder<TicketingDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=unused;TrustServerCertificate=True")
            .Options;
        using var context = new TicketingDbContext(options);

        var ticket = context.Model.FindEntityType(typeof(Ticket));
        ticket.ShouldNotBeNull();
        ticket!.FindProperty(nameof(Ticket.SprintId)).ShouldNotBeNull();
        ticket.FindProperty(nameof(Ticket.StoryPoints))!.GetPrecision().ShouldBe(9);
        ticket.FindProperty(nameof(Ticket.StoryPoints))!.GetScale().ShouldBe(2);
        ticket.FindProperty(nameof(Ticket.OriginalEstimateMinutes)).ShouldNotBeNull();
        ticket.GetIndexes().ShouldContain(index => index.Properties.Any(property => property.Name == nameof(Ticket.SprintId)));

        var sprint = context.Model.FindEntityType(typeof(TicketSprint));
        sprint.ShouldNotBeNull();
        sprint!.GetTableName().ShouldBe("SufiHelpDesk.Ticketing.TicketSprints");
        sprint.FindProperty(nameof(TicketSprint.State)).ShouldNotBeNull();

        var change = context.Model.FindEntityType(typeof(TicketSprintScopeChange));
        change.ShouldNotBeNull();
        change!.GetTableName().ShouldBe("SufiHelpDesk.Ticketing.TicketSprintScopeChanges");
        change.GetIndexes().ShouldContain(index =>
            index.Properties.Select(property => property.Name).SequenceEqual(new[]
            {
                nameof(TicketSprintScopeChange.SprintId),
                nameof(TicketSprintScopeChange.OccurredAt)
            }));
    }
}
