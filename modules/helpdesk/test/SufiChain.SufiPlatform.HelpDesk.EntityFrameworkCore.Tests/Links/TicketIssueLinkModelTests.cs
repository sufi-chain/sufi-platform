using Microsoft.EntityFrameworkCore;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public class TicketIssueLinkModelTests
{
    [Fact]
    public void Sql_model_maps_link_types_and_directed_links()
    {
        using var context = new TicketingDbContext(new DbContextOptionsBuilder<TicketingDbContext>()
            .UseSqlServer("Server=127.0.0.1;Database=unused;TrustServerCertificate=True")
            .Options);

        var type = context.Model.FindEntityType(typeof(TicketIssueLinkType));
        type.ShouldNotBeNull();
        type!.GetTableName().ShouldBe("SufiHelpDesk.Ticketing.TicketIssueLinkTypes");
        var typeKey = type.GetIndexes().Single(index => index.IsUnique && index.Properties.Any(property => property.Name == nameof(TicketIssueLinkType.Key)));
        typeKey.GetFilter().ShouldBe("[IsDeleted] = 0");
        typeKey.Properties.Select(property => property.Name).ShouldBe(new[]
        {
            nameof(TicketIssueLinkType.TenantId),
            nameof(TicketIssueLinkType.Key)
        });

        var link = context.Model.FindEntityType(typeof(TicketIssueLink));
        link.ShouldNotBeNull();
        link!.GetTableName().ShouldBe("SufiHelpDesk.Ticketing.TicketIssueLinks");
        var pair = link.GetIndexes().Single(index => index.IsUnique);
        pair.GetFilter().ShouldBe("[IsDeleted] = 0");
        pair.Properties.Select(property => property.Name).ShouldBe(new[]
        {
            nameof(TicketIssueLink.TenantId),
            nameof(TicketIssueLink.SourceTicketId),
            nameof(TicketIssueLink.TargetTicketId),
            nameof(TicketIssueLink.LinkTypeId)
        });
        link.GetIndexes().ShouldContain(index =>
            index.Properties.Select(property => property.Name).SequenceEqual(new[]
            {
                nameof(TicketIssueLink.TenantId),
                nameof(TicketIssueLink.TargetTicketId)
            }));
    }
}
