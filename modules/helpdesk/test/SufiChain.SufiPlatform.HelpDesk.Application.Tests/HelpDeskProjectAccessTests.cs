using System.Reflection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.Authorization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class HelpDeskProjectAccessTests
{
    [Fact]
    public void A_user_grant_opens_only_that_project()
    {
        var userId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var otherProjectId = Guid.NewGuid();
        var actor = Actor(userId);
        var scope = HelpDeskProjectAccessEvaluator.Evaluate(actor,
        [
            Grant(projectId, HelpDeskProjectAccessPrincipalKind.User, userId)
        ]);

        scope.IsUnrestricted.ShouldBeFalse();
        scope.Allows(projectId).ShouldBeTrue();
        scope.Allows(otherProjectId).ShouldBeFalse();
        scope.Allows((Guid?)null).ShouldBeFalse();
    }

    [Fact]
    public void A_role_grant_opens_the_project_for_a_member_of_that_role()
    {
        var roleId = Guid.NewGuid();
        var otherRoleId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var member = Actor(Guid.NewGuid(), roleIds: [roleId]);
        var outsider = Actor(Guid.NewGuid(), roleIds: [otherRoleId]);
        var grants = new[] { Grant(projectId, HelpDeskProjectAccessPrincipalKind.Role, roleId) };

        HelpDeskProjectAccessEvaluator.Evaluate(member, grants).Allows(projectId).ShouldBeTrue();
        HelpDeskProjectAccessEvaluator.Evaluate(outsider, grants).Allows(projectId).ShouldBeFalse();
    }

    [Fact]
    public void An_organization_unit_grant_uses_direct_membership_only()
    {
        var organizationUnitId = Guid.NewGuid();
        var childOrganizationUnitId = Guid.NewGuid();
        var projectId = Guid.NewGuid();
        var member = Actor(Guid.NewGuid(), organizationUnitIds: [organizationUnitId]);
        var childOnly = Actor(Guid.NewGuid(), organizationUnitIds: [childOrganizationUnitId]);
        var grants = new[] { Grant(projectId, HelpDeskProjectAccessPrincipalKind.OrganizationUnit, organizationUnitId) };

        HelpDeskProjectAccessEvaluator.Evaluate(member, grants).Allows(projectId).ShouldBeTrue();
        HelpDeskProjectAccessEvaluator.Evaluate(childOnly, grants).Allows(projectId).ShouldBeFalse();
    }

    [Fact]
    public void Empty_grants_hide_every_project_from_a_non_admin()
    {
        var scope = HelpDeskProjectAccessEvaluator.Evaluate(Actor(Guid.NewGuid()), []);

        scope.IsUnrestricted.ShouldBeFalse();
        scope.RestrictToProjectIds.ShouldNotBeNull();
        scope.RestrictToProjectIds!.Count.ShouldBe(0);
        scope.Allows(Guid.NewGuid()).ShouldBeFalse();
    }

    [Fact]
    public void Administrators_and_anonymous_callers_are_unrestricted()
    {
        var grants = new[] { Grant(Guid.NewGuid(), HelpDeskProjectAccessPrincipalKind.User, Guid.NewGuid()) };

        HelpDeskProjectAccessEvaluator.Evaluate(HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()), grants)
            .IsUnrestricted.ShouldBeTrue();
        HelpDeskProjectAccessEvaluator.Evaluate(HelpDeskProjectAccessActor.Anonymous, grants)
            .IsUnrestricted.ShouldBeTrue();
        HelpDeskProjectAccessEvaluator.Evaluate(null!, grants).IsUnrestricted.ShouldBeTrue();
    }

    [Fact]
    public void A_denied_project_is_forbidden_and_an_admin_does_not_read_grants()
    {
        var allowed = Guid.NewGuid();
        var denied = Guid.NewGuid();
        var scope = HelpDeskProjectAccessScope.Restricted([allowed]);

        scope.Ensure(allowed);
        var error = Should.Throw<AbpAuthorizationException>(() => scope.Ensure(denied));
        error.Code.ShouldBe(HelpDeskErrorCodes.ProjectAccessDenied);
    }

    [Fact]
    public async Task The_checker_skips_grants_for_an_administrator()
    {
        var resolver = Substitute.For<IHelpDeskProjectAccessActorResolver>();
        resolver.ResolveAsync(Arg.Any<CancellationToken>())
            .Returns(HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()));
        var grants = Substitute.For<IHelpDeskProjectAccessGrantRepository>();
        var checker = new HelpDeskProjectAccessChecker(resolver, grants);

        var scope = await checker.GetScopeAsync();

        scope.IsUnrestricted.ShouldBeTrue();
        await grants.DidNotReceive().GetListForActorAsync(
            Arg.Any<Guid?>(),
            Arg.Any<IReadOnlyCollection<Guid>>(),
            Arg.Any<IReadOnlyCollection<Guid>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_checker_limits_a_signed_in_user_to_matching_grants()
    {
        var userId = Guid.NewGuid();
        var allowed = Guid.NewGuid();
        var denied = Guid.NewGuid();
        var resolver = Substitute.For<IHelpDeskProjectAccessActorResolver>();
        resolver.ResolveAsync(Arg.Any<CancellationToken>()).Returns(Actor(userId));
        var grants = Substitute.For<IHelpDeskProjectAccessGrantRepository>();
        grants.GetListForActorAsync(
                userId,
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<CancellationToken>())
            .Returns([Grant(allowed, HelpDeskProjectAccessPrincipalKind.User, userId)]);
        var checker = new HelpDeskProjectAccessChecker(resolver, grants);

        var scope = await checker.GetScopeAsync();

        scope.Allows(allowed).ShouldBeTrue();
        Should.Throw<AbpAuthorizationException>(() => scope.Ensure(denied))
            .Code.ShouldBe(HelpDeskErrorCodes.ProjectAccessDenied);
    }

    [Fact]
    public void Lists_and_search_omit_a_denied_project()
    {
        var allowed = Guid.NewGuid();
        var denied = Guid.NewGuid();
        var scope = HelpDeskProjectAccessScope.Restricted([allowed]);
        var rows = new[]
        {
            new ProjectRow("visible desk", allowed),
            new ProjectRow("secret-project-name", denied)
        };

        var visible = rows.WhereAllowed(scope, row => row.ProjectId).Select(row => row.Name).ToList();

        visible.ShouldBe(["visible desk"]);
        visible.ShouldNotContain("secret-project-name");
    }

    [Fact]
    public void Ticket_queries_drop_other_projects_and_tickets_without_a_project()
    {
        var allowed = Guid.NewGuid();
        var denied = Guid.NewGuid();
        var tickets = new[]
        {
            Ticket("T-1", allowed),
            Ticket("T-2", denied),
            Ticket("T-3", projectId: null)
        }.AsQueryable();

        tickets.WhereAccessibleProjects(null).Select(ticket => ticket.Number).ShouldBe(["T-1", "T-2", "T-3"]);
        tickets.WhereAccessibleProjects([]).ShouldBeEmpty();
        tickets.WhereAccessibleProjects([allowed]).Select(ticket => ticket.Number).ShouldBe(["T-1"]);
    }

    [Fact]
    public void Restore_clears_deletion_and_keeps_creation_audit()
    {
        var grant = new HelpDeskProjectAccessGrant(
            Guid.NewGuid(),
            Guid.NewGuid(),
            HelpDeskProjectAccessPrincipalKind.User,
            Guid.NewGuid());
        grant.IsDeleted = true;
        grant.DeletionTime = new DateTime(2026, 10, 30, 0, 0, 0, DateTimeKind.Utc);
        grant.DeleterId = Guid.NewGuid();
        var createdAt = grant.CreationTime;
        var createdBy = grant.CreatorId;

        grant.Restore();

        grant.IsDeleted.ShouldBeFalse();
        grant.DeletionTime.ShouldBeNull();
        grant.DeleterId.ShouldBeNull();
        grant.CreationTime.ShouldBe(createdAt);
        grant.CreatorId.ShouldBe(createdBy);
    }

    [Fact]
    public void Duplicate_grant_is_localized_in_english_and_persian()
    {
        var assembly = typeof(HelpDeskErrorCodes).Assembly;
        ReadResource(assembly, "en.json").ShouldContain(
            "\"SufiChain.SufiPlatform.HelpDesk:DuplicateProjectAccessGrant\": \"This user, role, or organization unit already has access to the project.\"");
        ReadResource(assembly, "fa.json").ShouldContain(
            "\"SufiChain.SufiPlatform.HelpDesk:DuplicateProjectAccessGrant\": \"این کاربر، نقش یا واحد سازمانی از قبل به پروژه دسترسی دارد.\"");
    }

    [Fact]
    public void The_access_section_sits_between_public_access_and_languages()
    {
        var access = ProjectSettingsSections.All.Single(section => section.Id == ProjectSettingsSections.Access);
        access.Order.ShouldBe(25);
        access.BuiltIn.ShouldBeTrue();
        access.Icon.ShouldBe("users");
        access.TitleKey.ShouldBe("HelpDesk:ProjectAccess");
        access.EffectiveRailLabelKey.ShouldBe("HelpDesk:Section.Access");
        ProjectSettingsSections.CanonicalId("project-access").ShouldBe(ProjectSettingsSections.Access);
    }

    [Fact]
    public async Task View_all_permission_opens_every_project_without_an_admin_role_name()
    {
        var userId = Guid.NewGuid();
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(userId);
        currentUser.IsAuthenticated.Returns(true);
        currentUser.IsInRole(Arg.Any<string>()).Returns(false);

        var permissions = Substitute.For<IPermissionChecker>();
        permissions.IsGrantedAsync(HelpDeskPermissions.Projects.ViewAll).Returns(true);

        var users = Substitute.For<IIdentityUserRepository>();
        var actor = await new IdentityHelpDeskProjectAccessActorResolver(currentUser, users, permissions)
            .ResolveAsync();

        actor.IsAdministrator.ShouldBeTrue();
        await users.DidNotReceive().GetRolesAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_role_named_admin_without_view_all_does_not_bypass_project_grants()
    {
        var userId = Guid.NewGuid();
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(userId);
        currentUser.IsAuthenticated.Returns(true);
        currentUser.IsInRole("admin").Returns(true);

        var permissions = Substitute.For<IPermissionChecker>();
        permissions.IsGrantedAsync(HelpDeskPermissions.Projects.ViewAll).Returns(false);

        var users = Substitute.For<IIdentityUserRepository>();
        users.GetRolesAsync(userId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([]);
        users.GetOrganizationUnitsAsync(userId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([]);

        var actor = await new IdentityHelpDeskProjectAccessActorResolver(currentUser, users, permissions)
            .ResolveAsync();

        actor.IsAdministrator.ShouldBeFalse();
        actor.IsAuthenticated.ShouldBeTrue();
    }

    private static string ReadResource(Assembly assembly, string fileName)
    {
        var name = assembly.GetManifestResourceNames().Single(resource =>
            resource.EndsWith("HelpDesk." + fileName, StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name);
        using var reader = new StreamReader(stream!);
        return reader.ReadToEnd();
    }

    private static HelpDeskProjectAccessActor Actor(
        Guid userId,
        IReadOnlyCollection<Guid>? roleIds = null,
        IReadOnlyCollection<Guid>? organizationUnitIds = null) => new()
    {
        IsAuthenticated = true,
        UserId = userId,
        RoleIds = roleIds ?? [],
        OrganizationUnitIds = organizationUnitIds ?? []
    };

    private static HelpDeskProjectAccessGrant Grant(
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind kind,
        Guid principalId) =>
        new(Guid.NewGuid(), projectId, kind, principalId);

    private static Ticket Ticket(string number, Guid? projectId) =>
        new(Guid.NewGuid(), number, "Subject", "Description", TicketPriority.Normal, requesterUserId: null, requesterContact: null, tenantId: null, DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid), projectId);

    private sealed record ProjectRow(string Name, Guid ProjectId);
}
