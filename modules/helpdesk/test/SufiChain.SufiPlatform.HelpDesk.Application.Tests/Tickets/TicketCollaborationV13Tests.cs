using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Engines;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Tickets;

public class TicketCollaborationV13Tests
{
    [Fact]
    public void Mention_parser_ignores_email_addresses_and_keeps_the_first_spelling()
    {
        var names = TicketMentionParser.Parse("Write a@b.co then @Ada and again @ada,");

        names.ShouldBe(["Ada"]);
    }

    [Fact]
    public void Transition_screen_requires_the_form_then_a_comment_then_each_field()
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        var custom = workflow.AddStatus(new TicketWorkflowStatus(
            Guid.NewGuid(), null, workflow.Id, "screened", 8, "#000000", false, false, false, false, false, true, null));
        var transition = new TicketWorkflowTransition(
            Guid.NewGuid(), null, workflow.Id, workflow.InitialStatus.Id, custom.Id, "Screen", null);
        var formId = Guid.NewGuid();
        transition.SetScreen(formId, requireComment: true);
        workflow.AddTransition(transition);
        var ticket = NewTicket(workflow);
        var now = new DateTime(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

        Should.Throw<BusinessException>(() => ticket.TransitionTo(custom.Id, now))
            .Code.ShouldBe(TicketingErrorCodes.TransitionScreenFormUnavailable);
        Should.Throw<BusinessException>(() => ticket.TransitionTo(custom.Id, now, null, null, "  ", new Dictionary<string, string?>(), ["reason"]))
            .Code.ShouldBe(TicketingErrorCodes.TransitionScreenCommentRequired);
        Should.Throw<BusinessException>(() => ticket.TransitionTo(custom.Id, now, null, null, "because", new Dictionary<string, string?>(), ["reason"]))
            .Code.ShouldBe(TicketingErrorCodes.TransitionScreenFieldRequired);

        ticket.TransitionTo(custom.Id, now, null, null, "because", new Dictionary<string, string?> { ["reason"] = "customer asked" }, ["reason"]);

        ticket.RequireStatus().Id.ShouldBe(custom.Id);
    }

    [Fact]
    public void Saved_filter_query_is_stored_and_sharing_does_not_grant_edit()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var filter = new TicketSavedFilter(Guid.NewGuid(), null, owner, "Mine");
        filter.SetQuery("status = Open");

        filter.Query.ShouldBe("status = Open");
        filter.CanRead(other).ShouldBeFalse();
        filter.CanChange(owner).ShouldBeTrue();
        filter.SetSharing(true);
        filter.CanRead(other).ShouldBeTrue();
        filter.CanChange(other).ShouldBeFalse();
    }

    [Fact]
    public void Watchers_are_extra_recipients_and_a_mention_does_not_add_the_requester()
    {
        var requester = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var watcher = Guid.NewGuid();
        var context = new TicketNotificationContext
        {
            RequesterUserId = requester,
            ActorUserId = actor,
            ExtraRecipientUserIds = [watcher, actor]
        };

        TicketNotificationAudience.ExplicitUserIds(context).ShouldBe([requester, watcher]);

        context.LimitToExtraRecipients = true;
        TicketNotificationAudience.ExplicitUserIds(context).ShouldBe([watcher]);
    }

    private static Ticket NewTicket(TicketWorkflow workflow) => new(
        Guid.NewGuid(),
        "T-C2",
        "Screen",
        "Transition screen",
        TicketPriority.Normal,
        Guid.NewGuid(),
        "qa@offline.test",
        null,
        workflow);
}
