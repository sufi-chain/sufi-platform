using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

public class TicketBoardQuickFilterJqlTests
{
    private static readonly DateTime Now = new(2026, 12, 3, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Chips_round_trip_through_jql_and_keep_the_other_clauses()
    {
        var label = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var issueType = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var epic = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var open = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var done = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var vocabulary = Vocabulary(label, issueType, open, done);
        var filter = new TicketBoardQuickFilter
        {
            MyIssues = true,
            AssigneeId = Guid.NewGuid(),
            LabelId = label,
            IssueTypeId = issueType,
            EpicId = epic,
            Priority = TicketPriority.High,
            DueSoon = true,
            StatusIds = [done, open]
        };

        var saved = TicketBoardQuickFilterJql.Merge(
            "priority = Low AND sprint IN (openSprints()) ORDER BY priority DESC",
            filter,
            vocabulary,
            Now);

        saved.ShouldBe(
            "assignee = currentUser() AND labels = \"Bug\" AND issueType = \"Story\" AND epic = \"33333333-3333-3333-3333-333333333333\" " +
            "AND priority = High AND due <= \"2026-12-10\" AND status IN (\"Open\", \"Done\") " +
            "AND sprint IN (openSprints()) ORDER BY priority DESC");

        var read = TicketBoardQuickFilterJql.Read(saved, vocabulary, Now);
        read.MyIssues.ShouldBeTrue();
        read.AssigneeId.ShouldBeNull();
        read.LabelId.ShouldBe(label);
        read.IssueTypeId.ShouldBe(issueType);
        read.EpicId.ShouldBe(epic);
        read.Priority.ShouldBe(TicketPriority.High);
        read.DueSoon.ShouldBeTrue();
        read.StatusIds.ShouldBe([done, open], ignoreOrder: true);
    }

    [Fact]
    public void A_date_outside_the_week_and_an_or_query_stay_out_of_the_chips()
    {
        var vocabulary = Vocabulary(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var read = TicketBoardQuickFilterJql.Read("due <= \"2020-01-01\" AND priority = High OR labels = \"Bug\"", vocabulary, Now);
        read.DueSoon.ShouldBeFalse();
        read.Priority.ShouldBeNull();

        var kept = TicketBoardQuickFilterJql.Merge("priority = High OR labels = \"Bug\"", new TicketBoardQuickFilter(), vocabulary, Now);
        kept.ShouldNotBeNull();
        kept.ShouldContain("OR");
        kept.ShouldContain("priority = High");
        kept.ShouldContain("labels = \"Bug\"");
    }

    [Fact]
    public void Clearing_the_chips_removes_only_the_chip_clauses()
    {
        var vocabulary = Vocabulary(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        TicketBoardQuickFilterJql.Merge("assignee = currentUser() AND sprint = openSprints()", new TicketBoardQuickFilter(), vocabulary, Now)
            .ShouldBe("sprint = openSprints()");
        TicketBoardQuickFilterJql.Merge("not jql !!!", new TicketBoardQuickFilter(), vocabulary, Now)
            .ShouldBe("not jql !!!");
    }

    private static TicketBoardQuickFilterVocabulary Vocabulary(Guid label, Guid issueType, Guid open, Guid done) => new()
    {
        Labels = new Dictionary<Guid, string> { [label] = "Bug" },
        IssueTypes = new Dictionary<Guid, string> { [issueType] = "Story" },
        Statuses = new Dictionary<Guid, string> { [open] = "Open", [done] = "Done" }
    };
}
