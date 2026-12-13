using SufiChain.SufiPlatform.HelpDesk.LiveChat.Handoff;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;
using Shouldly;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

public class LiveChatMyActiveFilterTests
{
    [Fact]
    public void GetMyActive_WithInboxId_ReturnsOnlyThatInbox()
    {
        var op = Guid.NewGuid();
        var inboxA = Guid.NewGuid();
        var inboxB = Guid.NewGuid();
        var mine = Open(inboxA);
        var otherInbox = Open(inboxB);
        var waiting = Open(inboxA);
        mine.AssignToOperator(op, LiveChatHandoffReason.OperatorClaimed, DateTime.UtcNow);
        otherInbox.AssignToOperator(op, LiveChatHandoffReason.OperatorClaimed, DateTime.UtcNow);

        var matched = LiveChatMyActiveFilter.Apply(new[] { mine, otherInbox, waiting }.AsQueryable(), op, inboxA).ToList();

        matched.Count.ShouldBe(1);
        matched[0].Id.ShouldBe(mine.Id);
    }

    [Fact]
    public void GetMyActive_NoInboxId_Unchanged()
    {
        var op = Guid.NewGuid();
        var inboxA = Guid.NewGuid();
        var inboxB = Guid.NewGuid();
        var first = Open(inboxA);
        var second = Open(inboxB);
        first.AssignToOperator(op, LiveChatHandoffReason.OperatorClaimed, DateTime.UtcNow);
        second.AssignToOperator(op, LiveChatHandoffReason.OperatorClaimed, DateTime.UtcNow);

        var matched = LiveChatMyActiveFilter.Apply(new[] { first, second }.AsQueryable(), op, null).ToList();

        matched.Count.ShouldBe(2);
    }

    private static LiveChatSessionProfile Open(Guid inboxId) =>
        new(Guid.NewGuid(), Guid.NewGuid(), inboxId, Guid.NewGuid(), true, "visitor", null);
}
