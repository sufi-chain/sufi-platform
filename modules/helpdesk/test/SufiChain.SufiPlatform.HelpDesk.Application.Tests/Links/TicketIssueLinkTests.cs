using Shouldly;
using SufiChain.SufiPlatform.HelpDesk;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Links;

public class TicketIssueLinkTests
{
    [Fact]
    public void A_ticket_cannot_link_to_itself()
    {
        var id = Guid.NewGuid();

        var error = Should.Throw<BusinessException>(() => TicketIssueLinkRules.Orient(id, id, TicketIssueLinkDirection.Outward));

        error.Code.ShouldBe(TicketingErrorCodes.IssueLinkSelf);
    }

    [Fact]
    public void Inward_stores_the_other_ticket_as_the_source()
    {
        var current = Guid.NewGuid();
        var other = Guid.NewGuid();

        var outward = TicketIssueLinkRules.Orient(current, other, TicketIssueLinkDirection.Outward);
        var inward = TicketIssueLinkRules.Orient(current, other, TicketIssueLinkDirection.Inward);

        outward.SourceTicketId.ShouldBe(current);
        outward.TargetTicketId.ShouldBe(other);
        inward.SourceTicketId.ShouldBe(other);
        inward.TargetTicketId.ShouldBe(current);
    }

    [Fact]
    public void The_same_direction_is_a_duplicate_and_a_symmetric_reverse_is_too()
    {
        var typeId = Guid.NewGuid();
        var source = Guid.NewGuid();
        var target = Guid.NewGuid();
        var existing = new[]
        {
            new TicketIssueLink(Guid.NewGuid(), null, typeId, source, target)
        };

        Should.Throw<BusinessException>(() =>
                TicketIssueLinkRules.EnsureNotDuplicate(existing, typeId, source, target, symmetric: false))
            .Code.ShouldBe(TicketingErrorCodes.IssueLinkDuplicate);
        Should.Throw<BusinessException>(() =>
                TicketIssueLinkRules.EnsureNotDuplicate(existing, typeId, target, source, symmetric: true))
            .Code.ShouldBe(TicketingErrorCodes.IssueLinkDuplicate);
    }

    [Fact]
    public void Blocks_the_other_way_is_a_second_link()
    {
        var typeId = Guid.NewGuid();
        var source = Guid.NewGuid();
        var target = Guid.NewGuid();
        var existing = new[]
        {
            new TicketIssueLink(Guid.NewGuid(), null, typeId, source, target)
        };

        TicketIssueLinkRules.EnsureNotDuplicate(existing, typeId, target, source, symmetric: false);

        var reverse = new TicketIssueLink(Guid.NewGuid(), null, typeId, target, source);
        reverse.DirectionFrom(source).ShouldBe(TicketIssueLinkDirection.Inward);
        reverse.OtherTicketId(source).ShouldBe(target);
    }

    [Fact]
    public void A_custom_key_rejects_spaces()
    {
        var error = Should.Throw<BusinessException>(() => TicketIssueLinkType.NormalizeKey("my type"));

        error.Code.ShouldBe(TicketingErrorCodes.IssueLinkTypeKeyInvalid);
    }

    [Fact]
    public void Seeded_types_are_duplicates_relates_and_blocks()
    {
        TicketIssueLinkTypeCatalog.SystemTypes.Select(type => type.Key).ShouldBe(
        [
            TicketIssueLinkTypeKeys.Duplicates,
            TicketIssueLinkTypeKeys.Relates,
            TicketIssueLinkTypeKeys.Blocks
        ]);
        TicketIssueLinkTypeCatalog.SystemTypes.Single(type => type.Key == TicketIssueLinkTypeKeys.Relates).IsSymmetric.ShouldBeTrue();
    }

    [Fact]
    public void Both_tickets_record_the_link_from_their_own_side()
    {
        var projectA = Guid.NewGuid();
        var projectB = Guid.NewGuid();
        var source = Ticket(projectA, "HD-1", "Alpha");
        var target = Ticket(projectB, "HD-2", "Beta");
        var type = new TicketIssueLinkType(Guid.NewGuid(), null, "blocks", "blocks", "is blocked by", true, false);
        var at = new DateTime(2026, 12, 3, 8, 0, 0, DateTimeKind.Utc);

        TicketIssueLinkHistory.Record(source, target, type, TicketIssueLinkDirection.Outward, TicketEventType.IssueLinked, at, Guid.NewGuid());
        TicketIssueLinkHistory.Record(target, source, type, TicketIssueLinkDirection.Inward, TicketEventType.IssueLinked, at, Guid.NewGuid());

        var sourceEvent = source.Events.Single(item => item.EventType == TicketEventType.IssueLinked);
        var targetEvent = target.Events.Single(item => item.EventType == TicketEventType.IssueLinked);
        sourceEvent.ExtraProperties[TicketIssueLinkEventKeys.OtherTicketNumber].ShouldBe("HD-2");
        sourceEvent.ExtraProperties[TicketIssueLinkEventKeys.Direction].ShouldBe(nameof(TicketIssueLinkDirection.Outward));
        sourceEvent.ExtraProperties[TicketIssueLinkEventKeys.RelationName].ShouldBe("blocks");
        targetEvent.ExtraProperties[TicketIssueLinkEventKeys.OtherTicketNumber].ShouldBe("HD-1");
        targetEvent.ExtraProperties[TicketIssueLinkEventKeys.Direction].ShouldBe(nameof(TicketIssueLinkDirection.Inward));
        targetEvent.ExtraProperties[TicketIssueLinkEventKeys.RelationName].ShouldBe("is blocked by");
    }

    [Fact]
    public void Adding_a_link_requires_access_to_both_projects()
    {
        var allowed = Guid.NewGuid();
        var denied = Guid.NewGuid();
        var scope = HelpDeskProjectAccessScope.Restricted([allowed]);

        TicketIssueLinkAccess.EnsureBoth(scope, allowed, allowed);
        var error = Should.Throw<AbpAuthorizationException>(() => TicketIssueLinkAccess.EnsureBoth(scope, allowed, denied));

        error.Code.ShouldBe(HelpDeskErrorCodes.ProjectAccessDenied);
    }

    [Fact]
    public void Search_hides_the_current_ticket_and_projects_outside_the_scope()
    {
        var allowed = Guid.NewGuid();
        var denied = Guid.NewGuid();
        var current = Ticket(allowed, "HD-1", "Current");
        var visible = Ticket(allowed, "HD-2", "Visible");
        var hidden = Ticket(denied, "HD-3", "Hidden");
        var scope = HelpDeskProjectAccessScope.Restricted([allowed]);

        var candidates = TicketIssueLinkAccess.VisibleCandidates([current, visible, hidden], scope, current.Id);

        candidates.Select(ticket => ticket.Number).ShouldBe(["HD-2"]);
    }

    [Fact]
    public void A_board_count_includes_both_ends_of_a_link()
    {
        var left = Guid.NewGuid();
        var right = Guid.NewGuid();
        var outsider = Guid.NewGuid();

        var counts = TicketIssueLinkCounts.Count(
            [(left, right), (right, outsider)],
            [left, right]);

        counts[left].ShouldBe(1);
        counts[right].ShouldBe(2);
        counts.ContainsKey(outsider).ShouldBeFalse();
    }

    [Fact]
    public void The_timeline_caption_localizes_a_system_type_and_keeps_a_custom_name()
    {
        string? Localize(string key) => key == "Ticketing:LinkType:blocks:Outward" ? "مسدود می‌کند" : null;

        TicketIssueLinkCaption.Format("blocks", "Outward", "blocks", "HD-9", Localize)
            .ShouldBe("مسدود می‌کند HD-9");
        TicketIssueLinkCaption.Format("vendor", "Outward", "depends on", "HD-4", Localize)
            .ShouldBe("depends on HD-4");
        TicketIssueLinkCaption.Format("blocks", "Outward", "blocks", "  ", Localize)
            .ShouldBeNull();
    }

    private static Ticket Ticket(Guid projectId, string number, string subject)
    {
        var workflow = DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid);
        return new Ticket(
            Guid.NewGuid(),
            number,
            subject,
            "Link coverage",
            TicketPriority.Normal,
            null,
            "qa@offline.test",
            null,
            workflow,
            projectId);
    }
}
