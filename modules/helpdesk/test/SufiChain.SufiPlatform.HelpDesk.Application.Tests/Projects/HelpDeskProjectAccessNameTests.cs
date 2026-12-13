using System.Linq.Expressions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.Domain.Entities.Events;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk;

public class HelpDeskProjectAccessNameTests
{
    [Fact]
    public async Task GetList_RoleGrant_ReturnsRoleName()
    {
        var projectId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var grant = new HelpDeskProjectAccessGrant(
            Guid.NewGuid(),
            projectId,
            HelpDeskProjectAccessPrincipalKind.Role,
            roleId);
        var roles = Substitute.For<IIdentityRoleRepository>();
        roles.FindAsync(roleId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(new IdentityRole(roleId, "Agents"));
        var service = Service(Grants(projectId, grant), roles);

        var items = await service.GetListAsync(projectId);

        items.Single().PrincipalDisplayName.ShouldBe("Agents");
        items.Single().PrincipalMissing.ShouldBeFalse();
    }

    [Fact]
    public async Task GetList_DeletedRole_ReturnsPrincipalMissing()
    {
        var projectId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var grant = new HelpDeskProjectAccessGrant(
            Guid.NewGuid(),
            projectId,
            HelpDeskProjectAccessPrincipalKind.Role,
            roleId);
        var roles = Substitute.For<IIdentityRoleRepository>();
        roles.FindAsync(roleId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((IdentityRole?)null);
        var service = Service(Grants(projectId, grant), roles);

        var items = await service.GetListAsync(projectId);

        items.Single().PrincipalDisplayName.ShouldBeNull();
        items.Single().PrincipalMissing.ShouldBeTrue();
    }

    [Fact]
    public async Task DeleteRole_RevokesItsProjectGrants()
    {
        var roleId = Guid.NewGuid();
        var grant = new HelpDeskProjectAccessGrant(
            Guid.NewGuid(),
            Guid.NewGuid(),
            HelpDeskProjectAccessPrincipalKind.Role,
            roleId);
        var grants = Substitute.For<IHelpDeskProjectAccessGrantRepository>();
        grants.GetListAsync(
                Arg.Any<Expression<Func<HelpDeskProjectAccessGrant, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns([grant]);
        var handler = new HelpDeskProjectAccessPrincipalDeletedHandler(grants);

        await handler.HandleEventAsync(new EntityDeletedEventData<IdentityRole>(new IdentityRole(roleId, "Agents")));

        await grants.Received(1).DeleteAsync(grant, false, Arg.Any<CancellationToken>());
    }

    private static IHelpDeskProjectAccessGrantRepository Grants(Guid projectId, HelpDeskProjectAccessGrant grant)
    {
        var grants = Substitute.For<IHelpDeskProjectAccessGrantRepository>();
        grants.GetListByProjectAsync(projectId, Arg.Any<CancellationToken>())
            .Returns([grant]);
        return grants;
    }

    private static HelpDeskProjectAccessAppService Service(
        IHelpDeskProjectAccessGrantRepository grants,
        IIdentityRoleRepository roles) =>
        new(
            grants,
            Substitute.For<IHelpDeskProjectRepository>(),
            Substitute.For<IIdentityUserRepository>(),
            roles,
            Substitute.For<IOrganizationUnitRepository>());
}
