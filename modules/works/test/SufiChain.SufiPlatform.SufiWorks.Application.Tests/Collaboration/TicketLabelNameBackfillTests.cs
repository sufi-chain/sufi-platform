using System.Reflection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using SufiChain.SufiPlatform.Tags.Tags;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Collaboration;

public class TicketLabelNameBackfillTests
{
    [Fact]
    public void Only_missing_ticket_label_links_are_packed()
    {
        var missing = Guid.NewGuid();
        var filled = Guid.NewGuid();
        var other = Guid.NewGuid();
        var names = TicketLabelNameBackfill.NamesForMissingTickets(
            [
                (missing, TicketingConsts.TicketLabelEntityType, "bug"),
                (missing, TicketingConsts.TicketLabelEntityType, "Feature"),
                (missing, "other", "secret"),
                (filled, TicketingConsts.TicketLabelEntityType, "old"),
                (other, TicketingConsts.TicketLabelEntityType, "   ")
            ],
            new HashSet<Guid> { missing, other });

        names.Keys.ShouldBe([missing]);
        names[missing].ShouldBe(["bug", "Feature"]);
        TicketJqlLabels.Pack(names[missing])!.ShouldContain(TicketJqlLabels.Needle("bug", substring: false));
        TicketJqlLabels.Pack(names[missing])!.ShouldContain(TicketJqlLabels.Needle("feature", substring: false));
    }

    [Fact]
    public async Task A_second_pass_does_not_write_a_ticket_that_already_has_label_names()
    {
        var ticketId = Guid.NewGuid();
        var tagId = Guid.NewGuid();
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var ticket = new Ticket(ticketId, "HD-1", "Subject", "Body", TicketPriority.Normal, null, null, null, workflow);
        var tags = Substitute.For<ITagRepository>();
        var links = Substitute.For<ITagLinkRepository>();
        var tickets = Substitute.For<ITicketRepository>();
        var tenant = Substitute.For<ICurrentTenant>();
        tags.GetListByScopeAsync(TicketingConsts.TicketLabelScope, null, Arg.Any<CancellationToken>())
            .Returns([new Tag(tagId, "bug", TicketingConsts.TicketLabelScope)]);
        links.GetListByTagAsync(tagId, null, Arg.Any<CancellationToken>())
            .Returns([new TagLink(Guid.NewGuid(), tagId, TicketingConsts.TicketLabelEntityType, ticketId)]);
        tickets.ListMissingLabelNamesAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns([ticket]);
        var backfill = new TicketLabelNameBackfill(tickets, tags, links, tenant);

        (await backfill.FillMissingAsync()).ShouldBe(1);
        ticket.LabelNames.ShouldContain(TicketJqlLabels.Needle("bug", substring: false));

        (await backfill.FillMissingAsync()).ShouldBe(0);
        await tickets.Received(1).UpdateAsync(ticket, true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void The_seed_runs_for_the_tenant_and_both_providers_select_null_label_names()
    {
        typeof(SufiChain.SufiPlatform.SufiWorks.Ticketing.Data.TicketLabelNameDataSeedContributor)
            .GetMethod(nameof(SufiChain.SufiPlatform.SufiWorks.Ticketing.Data.TicketLabelNameDataSeedContributor.SeedAsync))!
            .ShouldNotBeNull();
        Read("src/SufiChain.SufiPlatform.SufiWorks.Ticketing.Application/Data/TicketLabelNameDataSeedContributor.cs")
            .ShouldContain("FillMissingAsync");
        var ef = Read("src/SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore/Repositories/EfCoreTicketRepository.cs");
        var mongo = Read("src/SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB/Repositories/MongoTicketRepository.cs");
        ef.ShouldContain("TicketLabelNameFilter");
        mongo.ShouldContain("TicketLabelNameFilter");
        Read("src/SufiChain.SufiPlatform.SufiWorks.Ticketing.Domain/Tickets/TicketLabelNameFilter.cs")
            .ShouldContain("ticket.LabelNames == null");
    }

    [Fact]
    public void An_empty_id_list_matches_nothing_and_a_filled_name_is_left_out()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var missing = Ticket(workflow, "HD-1");
        var filled = Ticket(workflow, "HD-2");
        filled.SetLabelNames(["bug"]);
        var other = Ticket(workflow, "HD-3");
        var rows = new[] { missing, filled, other }.AsQueryable();

        TicketLabelNameFilter.Missing(rows, []).ShouldBeEmpty();
        TicketLabelNameFilter.Missing(rows, [missing.Id, filled.Id]).Select(ticket => ticket.Number).ShouldBe(["HD-1"]);
    }

    private static Ticket Ticket(TicketWorkflow workflow, string number) =>
        new(Guid.NewGuid(), number, number, "Body", TicketPriority.Normal, null, null, null, workflow);

    private static string Read(string relativePath)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "modules", "works", relativePath.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(relativePath);
    }
}
