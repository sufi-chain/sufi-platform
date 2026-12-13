using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketIssueHierarchyTests
{
    [Fact]
    public void Story_accepts_an_epic_parent_in_the_same_project()
    {
        var projectId = Guid.NewGuid();
        var epic = Type(projectId, "epic", TicketIssueTypeLevel.Epic);
        var story = Type(projectId, "story", TicketIssueTypeLevel.Story);
        var childId = Guid.NewGuid();
        var parentId = Guid.NewGuid();

        TicketHierarchyRules.Ensure(childId, story, parentId, epic, []);
    }

    [Fact]
    public void Subtask_rejects_an_epic_parent()
    {
        var projectId = Guid.NewGuid();
        var epic = Type(projectId, "epic", TicketIssueTypeLevel.Epic);
        var task = Type(projectId, "task", TicketIssueTypeLevel.Subtask);

        var error = Should.Throw<BusinessException>(() =>
            TicketHierarchyRules.Ensure(Guid.NewGuid(), task, Guid.NewGuid(), epic, []));

        error.Code.ShouldBe(TicketingErrorCodes.IssueParentLevel);
    }

    [Fact]
    public void Parent_in_another_project_is_refused()
    {
        var story = Type(Guid.NewGuid(), "story", TicketIssueTypeLevel.Story);
        var epic = Type(Guid.NewGuid(), "epic", TicketIssueTypeLevel.Epic);

        var error = Should.Throw<BusinessException>(() =>
            TicketHierarchyRules.Ensure(Guid.NewGuid(), story, Guid.NewGuid(), epic, []));

        error.Code.ShouldBe(TicketingErrorCodes.IssueParentProject);
    }

    [Fact]
    public void Ancestor_chain_refuses_a_cycle()
    {
        var projectId = Guid.NewGuid();
        var story = Type(projectId, "story", TicketIssueTypeLevel.Story);
        var epic = Type(projectId, "epic", TicketIssueTypeLevel.Epic);
        var childId = Guid.NewGuid();

        var error = Should.Throw<BusinessException>(() =>
            TicketHierarchyRules.Ensure(childId, story, Guid.NewGuid(), epic, [childId]));

        error.Code.ShouldBe(TicketingErrorCodes.IssueParentCycle);
    }

    [Fact]
    public void Ancestors_stop_when_the_chain_loops()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var parents = new Dictionary<Guid, Guid?> { [first] = second, [second] = first };

        var chain = TicketHierarchyRules.Ancestors(first, id => parents[id]);

        chain.Count.ShouldBe(3);
        chain[0].ShouldBe(first);
        chain[1].ShouldBe(second);
        chain[2].ShouldBe(first);
    }

    [Fact]
    public void Seed_key_rejects_spaces()
    {
        var error = Should.Throw<BusinessException>(() => TicketIssueType.NormalizeKey("My Type"));
        error.Code.ShouldBe(TicketingErrorCodes.IssueTypeKeyInvalid);
    }

    private static TicketIssueType Type(Guid projectId, string key, TicketIssueTypeLevel level) =>
        new(Guid.NewGuid(), null, projectId, key, key, level, 0);
}
