using System.Linq.Expressions;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.Tags.Tags;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardHostTests
{
    [Fact]
    public void Copy_keeps_columns_the_target_workflow_knows_and_drops_the_rest()
    {
        var open = Guid.NewGuid();
        var done = Guid.NewGuid();
        var mapped = TicketBoardProjectCopy.MapColumns(
            [
                new TicketBoardColumnCopySource("open", 1, 4),
                new TicketBoardColumnCopySource("missing", 0, 2),
                new TicketBoardColumnCopySource("done", 2, null),
                new TicketBoardColumnCopySource("open", 3, 9)
            ],
            new Dictionary<string, Guid>(StringComparer.Ordinal)
            {
                ["open"] = open,
                ["done"] = done
            },
            Guid.NewGuid);

        mapped.Select(column => column.WorkflowStatusId).ShouldBe([open, done]);
        mapped[0].SortOrder.ShouldBe(0);
        mapped[0].WipLimit.ShouldBe(4);
        mapped[1].WipLimit.ShouldBeNull();
    }

    [Fact]
    public void Copy_to_project_requires_ManageBoards_and_Projects_Default()
    {
        var policies = typeof(TicketBoardAppService)
            .GetMethod(nameof(TicketBoardAppService.CopyToProjectAsync))!
            .GetCustomAttributes<AuthorizeAttribute>()
            .Select(attribute => attribute.Policy)
            .ToList();

        policies.ShouldContain(TicketingPermissions.ManageBoards);
        policies.ShouldContain(HelpDeskPermissions.Projects.Default);
    }

    [Fact]
    public async Task Label_enricher_fills_labels_for_tickets_in_the_project()
    {
        var projectId = Guid.NewGuid();
        var otherProjectId = Guid.NewGuid();
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var inProject = new Ticket(Guid.NewGuid(), "HD-1", "One", "Body", TicketPriority.Normal, null, null, null, workflow, projectId);
        var outside = new Ticket(Guid.NewGuid(), "HD-2", "Two", "Body", TicketPriority.Normal, null, null, null, workflow, otherProjectId);
        var billing = new Tag(Guid.NewGuid(), "Billing", TicketingConsts.TicketLabelScope);
        var otherScope = new Tag(Guid.NewGuid(), "Ignore", "other.scope");
        var foreign = new Tag(Guid.NewGuid(), "Foreign", TicketingConsts.TicketLabelScope);
        var urgent = new Tag(Guid.NewGuid(), "Urgent", TicketingConsts.TicketLabelScope);

        var tickets = Substitute.For<ITicketRepository>();
        tickets.GetListAsync(Arg.Any<Expression<Func<Ticket, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([inProject, outside]);
        var links = Substitute.For<ITagLinkRepository>();
        links.GetListAsync(Arg.Any<Expression<Func<TagLink, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(
            [
                new TagLink(Guid.NewGuid(), urgent.Id, TicketingConsts.TicketLabelEntityType, inProject.Id),
                new TagLink(Guid.NewGuid(), billing.Id, TicketingConsts.TicketLabelEntityType, inProject.Id),
                new TagLink(Guid.NewGuid(), otherScope.Id, TicketingConsts.TicketLabelEntityType, inProject.Id),
                new TagLink(Guid.NewGuid(), foreign.Id, TicketingConsts.TicketLabelEntityType, outside.Id)
            ]);
        var tags = Substitute.For<ITagRepository>();
        tags.GetListAsync(Arg.Any<Expression<Func<Tag, bool>>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([billing, otherScope, foreign, urgent]);

        var cards = new List<TicketBoardCardModelDto>
        {
            new() { TicketId = inProject.Id },
            new() { TicketId = outside.Id }
        };
        await new TicketLabelCardEnricher(tickets, links, tags).EnrichAsync(projectId, cards);

        cards[0].Labels.ShouldBe(["Billing", "Urgent"]);
        cards[1].Labels.ShouldBeEmpty();
    }
}
