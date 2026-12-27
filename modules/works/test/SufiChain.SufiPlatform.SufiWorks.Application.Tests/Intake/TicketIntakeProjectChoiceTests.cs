using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiForms.Integration;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks;

public class TicketIntakeProjectChoiceTests
{
    [Fact]
    public async Task GetProjects_RestrictedUser_DoesNotAllowNoProject()
    {
        var userId = Guid.NewGuid();
        var granted = new HelpDeskProject(Guid.NewGuid(), "Desk A", "desk-a");
        var hidden = new HelpDeskProject(Guid.NewGuid(), "Desk B", "desk-b");
        var result = await GetProjectsAsync(
            new HelpDeskProjectAccessActor
            {
                IsAuthenticated = true,
                UserId = userId
            },
            [Grant(granted.Id, userId)],
            [granted, hidden]);

        result.AllowNoProject.ShouldBeFalse();
        result.Projects.Select(project => project.Name).ShouldBe(new[] { "Desk A" });
    }

    [Fact]
    public async Task GetProjects_ViewAllUser_RequiresProjectWhenTenantHasOne()
    {
        var granted = new HelpDeskProject(Guid.NewGuid(), "Desk A", "desk-a");
        var result = await GetProjectsAsync(
            HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()),
            [],
            [granted]);

        result.AllowNoProject.ShouldBeFalse();
        result.Projects.Select(project => project.Name).ShouldBe(new[] { "Desk A" });
    }

    [Fact]
    public async Task GetProjects_NoVisibleProject_AllowsNoProject()
    {
        var hidden = new HelpDeskProject(Guid.NewGuid(), "Desk B", "desk-b");
        var result = await GetProjectsAsync(
            new HelpDeskProjectAccessActor
            {
                IsAuthenticated = true,
                UserId = Guid.NewGuid()
            },
            [],
            [hidden]);

        result.AllowNoProject.ShouldBeTrue();
        result.Projects.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetProjects_NoProjects_AllowsNoProject()
    {
        var result = await GetProjectsAsync(
            HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()),
            [],
            []);

        result.AllowNoProject.ShouldBeTrue();
        result.Projects.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetProjects_ProjectWorkflow_ReportsItsInitialStatus()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Desk A", "desk-a");
        var workflow = new TicketWorkflow(Guid.NewGuid(), null, "Desk", project.Id, true);
        var status = new TicketWorkflowStatus(
            Guid.NewGuid(), null, workflow.Id, "open", 0, "#2563eb",
            true, false, false, false, false, true, null);
        status.Rename(new TicketWorkflowLocalizedText { En = "Open" }, new TicketWorkflowLocalizedText());
        workflow.AddStatus(status);
        var workflows = Substitute.For<ITicketWorkflowRepository>();
        workflows.FindDefaultForProjectAsync(project.Id, Arg.Any<CancellationToken>()).Returns(workflow);

        var result = await GetProjectsAsync(
            HelpDeskProjectAccessActor.Administrator(Guid.NewGuid()),
            [],
            [project],
            workflows);

        result.Projects.Single().InitialStatusName.ShouldBe("Open");
    }

    private static async Task<TicketIntakeProjectsDto> GetProjectsAsync(
        HelpDeskProjectAccessActor actor,
        IReadOnlyList<HelpDeskProjectAccessGrant> grants,
        IReadOnlyList<HelpDeskProject> projects,
        ITicketWorkflowRepository? workflows = null)
    {
        var catalog = Substitute.For<TicketIntakeCatalog>(
            Substitute.For<IFeatureChecker>(),
            Substitute.For<IRepository<HelpDeskProject, Guid>>(),
            Substitute.For<IRepository<TicketIntakeProfile, Guid>>(),
            Substitute.For<IRepository<TicketIntakeCategory, Guid>>(),
            Substitute.For<IRepository<TicketIntakeFormBinding, Guid>>(),
            Substitute.For<IOrganizationUnitRepository>());
        catalog.ListActiveAsync().Returns(projects.ToList());

        var resolver = Substitute.For<IHelpDeskProjectAccessActorResolver>();
        resolver.ResolveAsync(Arg.Any<CancellationToken>()).Returns(actor);
        var grantRepository = Substitute.For<IHelpDeskProjectAccessGrantRepository>();
        grantRepository.GetListForActorAsync(
                Arg.Any<Guid?>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<CancellationToken>())
            .Returns(grants.ToList());

        var service = new TicketIntakeAppService(
            catalog,
            Substitute.For<IRepository<TicketIntakeProfile, Guid>>(),
            Substitute.For<IRepository<TicketIntakeCategory, Guid>>(),
            Substitute.For<IRepository<TicketIntakeFormBinding, Guid>>(),
            Substitute.For<IRepository<TicketIntakeDraft, Guid>>(),
            Substitute.For<IFormDefinitionIntegrationService>(),
            Substitute.For<IFormChatIntakeIntegrationService>(),
            workflows ?? Substitute.For<ITicketWorkflowRepository>());

        var auth = new GrantingAuthorizationService(TicketingPermissions.Tickets.Create);
        var services = new ServiceCollection();
        services.AddSingleton<IAuthorizationService>(auth);
        services.AddSingleton<IAbpAuthorizationService>(auth);
        services.AddSingleton(resolver);
        services.AddSingleton(grantRepository);
        services.AddSingleton<IHelpDeskProjectAccessChecker>(new HelpDeskProjectAccessChecker(resolver, grantRepository));
        service.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return await service.GetProjectsAsync();
    }

    private static HelpDeskProjectAccessGrant Grant(Guid projectId, Guid userId) =>
        new(Guid.NewGuid(), projectId, HelpDeskProjectAccessPrincipalKind.User, userId);

    private sealed class GrantingAuthorizationService : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public GrantingAuthorizationService(params string[] granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity());

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(_granted.Contains(policyName) ? AuthorizationResult.Success() : AuthorizationResult.Failed());
    }
}
