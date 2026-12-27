using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Boards;

public class TicketBoardLaneQueryTests
{
    private static readonly Guid Column = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Other = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid User = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly DateTime Now = new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Quick_filters_combine_with_the_saved_query_and_the_column_status()
    {
        var label = Guid.NewGuid();
        var epic = Guid.NewGuid();
        var issueType = Guid.NewGuid();
        var kept = Guid.NewGuid();
        var filter = new TicketBoardQuickFilter
        {
            MyIssues = true,
            AssigneeId = Guid.NewGuid(),
            LabelId = label,
            IssueTypeId = issueType,
            EpicId = epic,
            Priority = TicketPriority.High,
            DueSoon = true,
            StatusIds = [Column, Other]
        };

        var criteria = filter.Compose(
            Column,
            "  printer  ",
            "  priority = High  ",
            User,
            Now,
            [kept, Guid.NewGuid()],
            [kept]);

        criteria.SkipColumn.ShouldBeFalse();
        criteria.Empty.ShouldBeFalse();
        criteria.SavedQuery.ShouldBe("priority = High");
        criteria.WorkflowStatusIds.ShouldBe([Column]);
        criteria.AssigneeId.ShouldBe(User);
        criteria.UnassignedOnly.ShouldBeFalse();
        criteria.IssueTypeId.ShouldBe(issueType);
        criteria.Priority.ShouldBe(TicketPriority.High);
        criteria.Keyword.ShouldBe("printer");
        criteria.DueOnOrBefore.ShouldBe(Now.AddDays(TicketBoardQuickFilter.DueSoonDays));
        criteria.TicketIds.ShouldBe([kept]);
    }

    [Fact]
    public void A_status_filter_skips_columns_outside_the_selection()
    {
        var filter = new TicketBoardQuickFilter { StatusIds = [Other] };
        var skipped = filter.Compose(Column, null, "status = open", User, Now, null, null);
        skipped.SkipColumn.ShouldBeTrue();
        skipped.SavedQuery.ShouldBe("status = open");
        filter.IncludesColumn(Other).ShouldBeTrue();
        filter.IncludesColumn(Column).ShouldBeFalse();
    }

    [Fact]
    public void My_issues_without_a_user_and_an_empty_epic_match_nothing()
    {
        var mine = new TicketBoardQuickFilter { MyIssues = true };
        mine.Compose(Column, null, null, null, Now, null, null).Empty.ShouldBeTrue();

        var epic = Guid.NewGuid();
        var filter = new TicketBoardQuickFilter { EpicId = epic, LabelId = Guid.NewGuid() };
        filter.Compose(Column, null, "  ", User, Now, [Guid.NewGuid()], []).Empty.ShouldBeTrue();
        TicketBoardQuickFilter.NormalizeQuery("  ").ShouldBeNull();
    }

    [Fact]
    public void Unassigned_and_a_missing_specific_assignee_stay_distinct()
    {
        var unassigned = new TicketBoardQuickFilter { UnassignedOnly = true, AssigneeId = User };
        var criteria = unassigned.Compose(Column, null, null, User, Now, null, null);
        criteria.UnassignedOnly.ShouldBeTrue();
        criteria.AssigneeId.ShouldBeNull();

        var missing = new TicketBoardQuickFilter { AssigneeId = Guid.Empty };
        missing.Compose(Column, null, null, User, Now, null, null).Empty.ShouldBeTrue();
    }

    [Fact]
    public void Epic_membership_includes_descendants_and_stops_on_a_cycle()
    {
        var epic = Row();
        var story = Row(epic.Id);
        var task = Row(story.Id);
        var orphan = Row();
        var loop = Row(epic.Id);
        epic.ParentTicketId = loop.Id;

        var ids = TicketBoardEpicMembership.TicketIdsInEpic(epic.Id, [epic, story, task, orphan, loop]);
        ids.ShouldContain(epic.Id);
        ids.ShouldContain(story.Id);
        ids.ShouldContain(task.Id);
        ids.ShouldContain(loop.Id);
        ids.ShouldNotContain(orphan.Id);
        TicketBoardEpicMembership.TicketIdsInEpic(Guid.NewGuid(), [epic]).ShouldBeEmpty();
    }

    [Fact]
    public void Ancestors_missing_from_the_page_are_returned_once()
    {
        var epic = Row();
        var story = Row(epic.Id);
        var task = Row(story.Id);
        var rows = new List<TicketHierarchyRow> { epic, story, task };

        var missing = TicketBoardEpicMembership.AncestorsMissingFrom([task.Id], rows);
        missing.Select(row => row.Id).ShouldBe([story.Id, epic.Id], ignoreOrder: true);

        TicketBoardEpicMembership.AncestorsMissingFrom([task.Id, story.Id, epic.Id], rows).ShouldBeEmpty();
    }

    [Fact]
    public void Due_date_and_ticket_id_filters_narrow_the_same_query()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var soon = Ticket("HD-1", workflow, new DateTime(2026, 6, 3, 0, 0, 0, DateTimeKind.Utc));
        var later = Ticket("HD-2", workflow, new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var overdue = Ticket("HD-3", workflow, new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc));
        var none = Ticket("HD-4", workflow, null);
        var horizon = new DateTime(2026, 6, 8, 0, 0, 0, DateTimeKind.Utc);

        var matched = TicketBoardColumnFilter.Apply(
                new[] { soon, later, overdue, none }.AsQueryable(),
                [soon.Id, later.Id, overdue.Id],
                horizon)
            .Select(ticket => ticket.Number)
            .OrderBy(number => number)
            .ToList();

        matched.ShouldBe(["HD-1", "HD-3"]);
        TicketBoardColumnFilter.Apply(new[] { soon }.AsQueryable(), [], null).ShouldBeEmpty();
    }

    [Fact]
    public void Column_reads_require_the_ticket_permission()
    {
        Authorize(nameof(TicketBoardLaneAppService.GetColumnAsync)).ShouldBe(TicketingPermissions.Tickets.Default);
        Authorize(nameof(TicketBoardLaneAppService.CheckSavedQueryAsync)).ShouldBe(TicketingPermissions.Tickets.Default);
        Authorize(nameof(TicketBoardLaneAppService.GetAncestorsAsync)).ShouldBe(TicketingPermissions.Tickets.Default);
        Authorize(nameof(TicketBoardLaneAppService.GetQuickFilterOptionsAsync)).ShouldBe(TicketingPermissions.Tickets.Default);
    }

    [Fact]
    public void Both_providers_and_the_list_api_keep_the_board_constraints()
    {
        var ef = Read("src/SufiChain.SufiPlatform.SufiWorks.Ticketing.EntityFrameworkCore/Repositories/EfCoreTicketRepository.cs");
        var mongo = Read("src/SufiChain.SufiPlatform.SufiWorks.Ticketing.MongoDB/Repositories/MongoTicketRepository.cs");
        var list = Read("src/SufiChain.SufiPlatform.SufiWorks.Ticketing.Application/Tickets/TicketAppService.cs");

        ef.ShouldContain("TicketBoardColumnFilter.Apply");
        ef.ShouldContain("EfCoreTicketJqlTranslator.Where");
        mongo.ShouldContain("TicketBoardColumnFilter.Apply");
        mongo.ShouldContain("MongoTicketJqlTranslator.Where");
        list.ShouldContain("dueOnOrBefore: input.DueOnOrBefore");
        list.ShouldContain("ticketIds: input.TicketIds");
    }

    private static TicketHierarchyRow Row(Guid? parent = null) => new()
    {
        Id = Guid.NewGuid(),
        ParentTicketId = parent,
        Number = "HD",
        Subject = "Work"
    };

    private static Ticket Ticket(string number, TicketWorkflow workflow, DateTime? due)
    {
        var ticket = new Ticket(Guid.NewGuid(), number, number, "Body", TicketPriority.Normal, null, null, null, workflow);
        ticket.SetDueDate(due);
        return ticket;
    }

    private static string Authorize(string method) =>
        typeof(TicketBoardLaneAppService).GetMethod(method)!.GetCustomAttribute<AuthorizeAttribute>()!.Policy!;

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
