using System.Linq.Expressions;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Presence;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Services;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

/// <summary>
/// QA §13.87. The ticket list names each row's project from one lookup per page,
/// and the project filter lists only the projects the caller can open.
/// </summary>
public class TicketListProjectFilterTests
{
    [Fact]
    public async Task GetList_ReturnsProjectName()
    {
        var desk = new HelpDeskProject(Guid.NewGuid(), "Desk A", "desk-a");
        var removed = Guid.NewGuid();
        var page = new List<Ticket>
        {
            Ticket("HD-1", desk.Id),
            Ticket("HD-2", removed),
            Ticket("HD-3", null)
        };

        var result = await GetListAsync(page, [desk], HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()), []);

        var named = result.Single(item => item.Number == "HD-1");
        named.ProjectId.ShouldBe(desk.Id);
        named.ProjectName.ShouldBe("Desk A");
        named.ProjectMissing.ShouldBeFalse();

        var missing = result.Single(item => item.Number == "HD-2");
        missing.ProjectId.ShouldBe(removed);
        missing.ProjectName.ShouldBeNull();
        missing.ProjectMissing.ShouldBeTrue();

        var none = result.Single(item => item.Number == "HD-3");
        none.ProjectId.ShouldBeNull();
        none.ProjectName.ShouldBeNull();
        none.ProjectMissing.ShouldBeFalse();
    }

    [Fact]
    public async Task GetProjectFilterOptions_RestrictedUser_ReturnsOnlyGrantedProjects()
    {
        var userId = Guid.NewGuid();
        var granted = new HelpDeskProject(Guid.NewGuid(), "Desk A", "desk-a");
        var hidden = new HelpDeskProject(Guid.NewGuid(), "Desk B", "desk-b");

        var result = await FilterOptionsAsync(
            [granted, hidden],
            new HelpDeskProjectAccessActor { IsAuthenticated = true, UserId = userId },
            [Grant(granted.Id, userId)]);

        result.AllowNoProject.ShouldBeFalse();
        result.Projects.Select(project => project.Name).ShouldBe(new[] { "Desk A" });
    }

    [Fact]
    public async Task GetProjectFilterOptions_Unrestricted_ReturnsAllTenantProjects()
    {
        var first = new HelpDeskProject(Guid.NewGuid(), "Desk A", "desk-a");
        var second = new HelpDeskProject(Guid.NewGuid(), "Desk B", "desk-b");

        var result = await FilterOptionsAsync(
            [second, first],
            HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()),
            []);

        result.AllowNoProject.ShouldBeTrue();
        result.Projects.Select(project => project.Name).ShouldBe(new[] { "Desk A", "Desk B" });
    }

    [Fact]
    public async Task GetList_ProjectIdOutsideScope_IsRefused()
    {
        var userId = Guid.NewGuid();
        var granted = new HelpDeskProject(Guid.NewGuid(), "Desk A", "desk-a");
        var hidden = Guid.NewGuid();
        var harness = Harness(
            [],
            [granted],
            new HelpDeskProjectAccessActor { IsAuthenticated = true, UserId = userId },
            [Grant(granted.Id, userId)]);

        var exception = await Should.ThrowAsync<AbpAuthorizationException>(() =>
            harness.Service.GetListAsync(new GetTicketsInput { ProjectId = hidden }));

        exception.ShouldNotBeNull();
        await harness.Tickets.DidNotReceiveWithAnyArgs().GetPagedListByQueueAsync(
            default, default, default, default, default, default, default, default, default, default, default, default, default, default, default, default, default);
    }

    [Fact]
    public async Task GetList_ProjectNames_OneLookupPerPage()
    {
        var desk = new HelpDeskProject(Guid.NewGuid(), "Desk A", "desk-a");
        var other = new HelpDeskProject(Guid.NewGuid(), "Desk B", "desk-b");
        var page = new List<Ticket>
        {
            Ticket("HD-1", desk.Id),
            Ticket("HD-2", desk.Id),
            Ticket("HD-3", other.Id),
            Ticket("HD-4", null)
        };
        var harness = Harness(page, [desk, other], HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()), []);

        var result = await harness.Service.GetListAsync(new GetTicketsInput());

        result.Items.Count.ShouldBe(4);
        await harness.Projects.Received(1).GetListAsync(
            Arg.Any<Expression<Func<HelpDeskProject, bool>>>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
        await harness.Projects.DidNotReceive().FindAsync(
            Arg.Any<Guid>(),
            Arg.Any<bool>(),
            Arg.Any<CancellationToken>());
    }

    private static async Task<List<TicketListDto>> GetListAsync(
        List<Ticket> page,
        IReadOnlyList<HelpDeskProject> projects,
        HelpDeskProjectAccessActor actor,
        IReadOnlyList<HelpDeskProjectAccessGrant> grants)
    {
        var harness = Harness(page, projects, actor, grants);
        var result = await harness.Service.GetListAsync(new GetTicketsInput());
        return result.Items.ToList();
    }

    private static async Task<TicketProjectFilterOptionsDto> FilterOptionsAsync(
        IReadOnlyList<HelpDeskProject> projects,
        HelpDeskProjectAccessActor actor,
        IReadOnlyList<HelpDeskProjectAccessGrant> grants)
    {
        var harness = Harness([], projects, actor, grants);
        return await harness.Service.GetProjectFilterOptionsAsync();
    }

    private static HarnessResult Harness(
        List<Ticket> page,
        IReadOnlyList<HelpDeskProject> projects,
        HelpDeskProjectAccessActor actor,
        IReadOnlyList<HelpDeskProjectAccessGrant> grants)
    {
        var tickets = Substitute.For<ITicketRepository>();
        tickets.GetCountByQueueAsync(
                default, default, default, default, default, default, default, default, default, default, default, default, default, default)
            .ReturnsForAnyArgs(page.Count);
        tickets.GetPagedListByQueueAsync(
                default, default, default, default, default, default, default, default, default, default, default, default, default, default, default, default, default)
            .ReturnsForAnyArgs(page);

        var projectRepository = Substitute.For<IHelpDeskProjectRepository>();
        projectRepository.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(projects.ToList());
        projectRepository.GetListAsync(
                Arg.Any<Expression<Func<HelpDeskProject, bool>>>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>())
            .Returns(projects.ToList());

        var resolver = Substitute.For<IHelpDeskProjectAccessActorResolver>();
        resolver.ResolveAsync(Arg.Any<CancellationToken>()).Returns(actor);
        var grantRepository = Substitute.For<IHelpDeskProjectAccessGrantRepository>();
        grantRepository.GetListForActorAsync(
                Arg.Any<Guid?>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<CancellationToken>())
            .Returns(grants.ToList());

        var catalog = Substitute.For<TicketIntakeCatalog>(
            Substitute.For<IFeatureChecker>(),
            Substitute.For<IRepository<HelpDeskProject, Guid>>(),
            Substitute.For<IRepository<TicketIntakeProfile, Guid>>(),
            Substitute.For<IRepository<TicketIntakeCategory, Guid>>(),
            Substitute.For<IRepository<TicketIntakeFormBinding, Guid>>(),
            Substitute.For<IOrganizationUnitRepository>());
        var service = new TicketAppService(
            tickets,
            Substitute.For<TicketManager>(Substitute.For<ITicketNumberGenerator>()),
            Substitute.For<ITicketAutomationOrchestrator>(),
            Substitute.For<IPresenceService>(),
            Substitute.For<IUnitOfWorkManager>(),
            Substitute.For<IIdentityUserRepository>(),
            Substitute.For<TicketIntakeAttacher>(
                catalog,
                Substitute.For<IRepository<TicketIntakeDraft, Guid>>(),
                Substitute.For<ICurrentUser>()));

        var services = new ServiceCollection();
        services.AddSingleton(resolver);
        services.AddSingleton(grantRepository);
        services.AddSingleton<IHelpDeskProjectAccessChecker>(new HelpDeskProjectAccessChecker(resolver, grantRepository));
        services.AddSingleton(projectRepository);
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return new HarnessResult(service, tickets, projectRepository);
    }

    private static HelpDeskProjectAccessGrant Grant(Guid projectId, Guid userId) =>
        new(Guid.NewGuid(), projectId, HelpDeskProjectAccessPrincipalKind.User, userId);

    private static Ticket Ticket(string number, Guid? projectId) =>
        new(Guid.NewGuid(), number, "Support request", "Private body", TicketPriority.Normal, Guid.NewGuid(), "requester@example.com", null, DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid), projectId);

    private sealed record HarnessResult(TicketAppService Service, ITicketRepository Tickets, IHelpDeskProjectRepository Projects);
}
