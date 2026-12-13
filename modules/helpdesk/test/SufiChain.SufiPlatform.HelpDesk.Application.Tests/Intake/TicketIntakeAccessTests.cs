using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using Volo.Abp.Features;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class TicketIntakeAccessTests
{
    [Fact]
    public void Dynamic_intake_defaults_to_off()
    {
        HelpDeskFeatures.Names.TicketingDynamicIntake.ShouldBe("SufiHelpDesk.Ticketing.DynamicIntake");
        var context = new FeatureDefinitionContext();
        new HelpDeskFeatureDefinitionProvider().Define(context);
        var group = context.GetGroupOrNull(HelpDeskFeatures.GroupName);
        group.ShouldNotBeNull();
        var feature = group!.Features.Single(item => item.Name == HelpDeskFeatures.Names.TicketingDynamicIntake);
        feature.DefaultValue.ShouldBe("false");
    }

    [Fact]
    public void A_tickets_my_user_sees_only_explicitly_granted_projects()
    {
        var userId = Guid.NewGuid();
        var grantedId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var hiddenId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var actor = PortalUser(userId);
        var grants = new[]
        {
            Grant(grantedId, HelpDeskProjectAccessPrincipalKind.User, userId)
        };
        var projects = new[]
        {
            Project(hiddenId, "secret-project-name"),
            Project(grantedId, "my desk")
        };

        var visible = TicketIntakeProjectAccess.Visible(isAdministrator: false, actor, grants, projects);

        visible.Select(project => project.Name).ShouldBe(new[] { "my desk" });
        visible.ShouldNotContain(project => project.Name == "secret-project-name");
        TicketIntakeProjectAccess.Allows(false, actor, grants, grantedId).ShouldBeTrue();
        TicketIntakeProjectAccess.Allows(false, actor, grants, hiddenId).ShouldBeFalse();
    }

    [Fact]
    public void An_anonymous_visitor_sees_no_project_names()
    {
        var grantedToSomeoneElse = Guid.Parse("33333333-3333-3333-3333-333333333333");
        var ungranted = Guid.Parse("44444444-4444-4444-4444-444444444444");
        var projects = new[]
        {
            Project(grantedToSomeoneElse, "granted-to-a-user"),
            Project(ungranted, "active-project-name")
        };
        projects[1].SetIsKnowledgeBasePublic(true);
        var grants = new[]
        {
            Grant(grantedToSomeoneElse, HelpDeskProjectAccessPrincipalKind.User, Guid.NewGuid())
        };

        var visible = TicketIntakeProjectAccess.Visible(
            isAdministrator: false,
            HelpDeskProjectAccessActor.Anonymous,
            grants,
            projects);

        visible.ShouldBeEmpty();
        TicketIntakeProjectAccess.Allows(false, HelpDeskProjectAccessActor.Anonymous, grants, grantedToSomeoneElse)
            .ShouldBeFalse();
        TicketIntakeProjectAccess.Allows(false, HelpDeskProjectAccessActor.Anonymous, grants, ungranted)
            .ShouldBeFalse();
    }

    [Fact]
    public void A_project_with_no_grants_is_visible_to_administrators_only()
    {
        var projectId = Guid.Parse("55555555-5555-5555-5555-555555555555");
        var projects = new[] { Project(projectId, "ungranted desk") };
        var portal = PortalUser(Guid.NewGuid());

        TicketIntakeProjectAccess.Visible(false, portal, [], projects).ShouldBeEmpty();
        TicketIntakeProjectAccess.Visible(
                true,
                HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()),
                [],
                projects)
            .Select(project => project.Name)
            .ShouldBe(new[] { "ungranted desk" });
    }

    [Fact]
    public void The_inbox_project_follows_the_same_grant_rule()
    {
        var inboxProjectId = Guid.Parse("66666666-6666-6666-6666-666666666666");
        var otherProjectId = Guid.Parse("77777777-7777-7777-7777-777777777777");
        var userId = Guid.NewGuid();
        var projects = new[]
        {
            Project(inboxProjectId, "inbox desk"),
            Project(otherProjectId, "other desk")
        };
        var grants = new[]
        {
            Grant(inboxProjectId, HelpDeskProjectAccessPrincipalKind.User, userId)
        };
        var portal = PortalUser(userId);

        TicketIntakeProjectAccess.Allows(false, HelpDeskProjectAccessActor.Anonymous, grants, inboxProjectId)
            .ShouldBeFalse();
        TicketIntakeProjectAccess.Visible(false, HelpDeskProjectAccessActor.Anonymous, grants, projects)
            .ShouldBeEmpty();

        TicketIntakeProjectAccess.Allows(false, portal, grants, inboxProjectId).ShouldBeTrue();
        TicketIntakeProjectAccess.Allows(false, portal, grants, otherProjectId).ShouldBeFalse();
        TicketIntakeProjectAccess.Visible(false, portal, grants, projects)
            .Select(project => project.Name)
            .ShouldBe(new[] { "inbox desk" });
    }

    private static HelpDeskProjectAccessActor PortalUser(Guid userId) => new()
    {
        IsAuthenticated = true,
        IsAdministrator = false,
        UserId = userId,
        RoleIds = [],
        OrganizationUnitIds = []
    };

    private static HelpDeskProject Project(Guid id, string name) =>
        new(id, name, name.Replace(' ', '-'));

    private static HelpDeskProjectAccessGrant Grant(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind kind,
        Guid principalId) =>
        new(Guid.NewGuid(), projectId, kind, principalId);
}
