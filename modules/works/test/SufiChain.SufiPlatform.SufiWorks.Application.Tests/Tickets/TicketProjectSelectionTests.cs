using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public class TicketProjectSelectionTests
{
    [Fact]
    public async Task Guard_RequiresProjectWhenTenantHasOne()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Desk", "desk");
        var guard = Guard(Unrestricted(), [project]);

        var error = await Should.ThrowAsync<BusinessException>(() => guard.EnsureAsync(null));

        error.Code.ShouldBe(TicketingErrorCodes.ProjectRequired);
    }

    [Fact]
    public async Task Guard_AllowsNoProjectWhenTenantHasNone()
    {
        var guard = Guard(Unrestricted(), []);

        await guard.EnsureAsync(null);
    }

    [Fact]
    public async Task Guard_AllowsNoProjectWhenActorCannotChooseOne()
    {
        var hidden = new HelpDeskProject(Guid.NewGuid(), "Hidden", "hidden");
        var guard = Guard(HelpDeskProjectAccessScope.Restricted([]), [hidden]);

        await guard.EnsureAsync(null);
    }

    [Fact]
    public async Task Guard_RejectsProjectTheUserCannotAccess()
    {
        var hidden = new HelpDeskProject(Guid.NewGuid(), "Hidden", "hidden");
        var granted = Guid.NewGuid();
        var guard = Guard(HelpDeskProjectAccessScope.Restricted([granted]), [hidden]);

        await Should.ThrowAsync<AbpAuthorizationException>(() => guard.EnsureAsync(hidden.Id));
    }

    [Fact]
    public async Task Guard_RejectsUnknownOrInactiveProject()
    {
        var inactive = new HelpDeskProject(Guid.NewGuid(), "Old", "old");
        inactive.Deactivate();
        var guard = Guard(Unrestricted(), [inactive]);

        var missing = await Should.ThrowAsync<BusinessException>(() => guard.EnsureAsync(Guid.NewGuid()));
        missing.Code.ShouldBe(TicketingErrorCodes.IntakeProjectNotFound);

        var closed = await Should.ThrowAsync<BusinessException>(() => guard.EnsureAsync(inactive.Id));
        closed.Code.ShouldBe(TicketingErrorCodes.IntakeProjectNotFound);
    }

    [Fact]
    public async Task Create_UsesProjectDefaultWorkflowStatus_AndRejectsAMissingProject()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Desk", "desk");
        var workflow = new TicketWorkflow(Guid.NewGuid(), null, "Desk flow", project.Id, true);
        var status = new TicketWorkflowStatus(
            Guid.NewGuid(), null, workflow.Id, "open", 0, "#2563eb",
            true, false, false, false, false, true, null);
        workflow.AddStatus(status);
        var harness = Harness(project, workflow);

        var missing = await Should.ThrowAsync<BusinessException>(() => harness.App.CreateAsync(Input(null)));
        missing.Code.ShouldBe(TicketingErrorCodes.ProjectRequired);
        await harness.Tickets.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);

        var created = await harness.App.CreateAsync(Input(project.Id));
        created.ProjectId.ShouldBe(project.Id);
        created.WorkflowStatusId.ShouldBe(status.Id);
    }

    [Fact]
    public async Task CreateFromChat_RequiresProjectWhenTenantHasOne()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Desk", "desk");
        var workflow = new TicketWorkflow(Guid.NewGuid(), null, "Desk flow", project.Id, true);
        var status = new TicketWorkflowStatus(
            Guid.NewGuid(), null, workflow.Id, "open", 0, "#2563eb",
            true, false, false, false, false, true, null);
        workflow.AddStatus(status);
        var harness = Harness(project, workflow);

        var missing = await Should.ThrowAsync<BusinessException>(
            () => harness.App.CreateTicketFromChatAsync(ChatInput(null)));
        missing.Code.ShouldBe(TicketingErrorCodes.ProjectRequired);
        await harness.Tickets.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);

        var created = await harness.App.CreateTicketFromChatAsync(ChatInput(project.Id));
        created.ProjectId.ShouldBe(project.Id);
        created.WorkflowStatusId.ShouldBe(status.Id);
    }

    private static CreateTicketInput Input(Guid? projectId) => new()
    {
        Subject = "Printer is down",
        Description = "It stopped this morning",
        ProjectId = projectId
    };

    private static CreateTicketFromChatInput ChatInput(Guid? projectId) => new()
    {
        PrimaryChatSessionId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
        Subject = "From the chat",
        Description = "The visitor asked for help",
        ProjectId = projectId
    };

    private static TicketProjectSelectionGuard Guard(HelpDeskProjectAccessScope scope, IReadOnlyList<HelpDeskProject> projects)
    {
        var repository = Substitute.For<IHelpDeskProjectRepository>();
        repository.GetActiveListAsync(Arg.Any<CancellationToken>()).Returns(projects.Where(project => project.IsActive).ToList());
        repository.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => projects.FirstOrDefault(project => project.Id == call.Arg<Guid>()));
        var access = Substitute.For<IHelpDeskProjectAccessChecker>();
        access.GetScopeAsync(Arg.Any<CancellationToken>()).Returns(scope);
        return new TicketProjectSelectionGuard(repository, access);
    }

    private static HelpDeskProjectAccessScope Unrestricted() => HelpDeskProjectAccessScope.Unrestricted;

    private static HarnessResult Harness(HelpDeskProject project, TicketWorkflow workflow)
    {
        var tickets = Substitute.For<ITicketRepository>();
        Ticket? stored = null;
        tickets.InsertAsync(Arg.Any<Ticket>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                stored = call.Arg<Ticket>();
                return stored;
            });
        tickets.GetAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ => stored!);

        var numbers = Substitute.For<ITicketNumberGenerator>();
        numbers.GenerateAsync(Arg.Any<CancellationToken>()).Returns("HD-1");
        var manager = new TicketManager(numbers);
        var orchestrator = Substitute.For<ITicketAutomationOrchestrator>();
        orchestrator.OnTicketCreatedAsync(Arg.Any<TicketAutomationContext>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var unitOfWork = Substitute.For<IUnitOfWork>();
        unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        var unitOfWorkManager = Substitute.For<IUnitOfWorkManager>();
        unitOfWorkManager.Current.Returns(unitOfWork);

        var catalog = Substitute.For<TicketIntakeCatalog>(
            Substitute.For<IFeatureChecker>(),
            Substitute.For<IRepository<HelpDeskProject, Guid>>(),
            Substitute.For<IRepository<TicketIntakeProfile, Guid>>(),
            Substitute.For<IRepository<TicketIntakeCategory, Guid>>(),
            Substitute.For<IRepository<TicketIntakeFormBinding, Guid>>(),
            Substitute.For<IOrganizationUnitRepository>());
        var attacher = Substitute.For<TicketIntakeAttacher>(
            catalog,
            Substitute.For<IRepository<TicketIntakeDraft, Guid>>(),
            Substitute.For<ICurrentUser>());
        attacher.ApplyAsync(Arg.Any<Ticket>(), Arg.Any<Guid?>(), Arg.Any<Guid?>(), Arg.Any<bool>())
            .Returns(Task.CompletedTask);

        var app = new TicketAppService(
            tickets,
            manager,
            orchestrator,
            Substitute.For<IPresenceService>(),
            unitOfWorkManager,
            Substitute.For<IIdentityUserRepository>(),
            attacher);

        var workflows = Substitute.For<ITicketWorkflowRepository>();
        workflows.FindDefaultForProjectAsync(project.Id, Arg.Any<CancellationToken>()).Returns(workflow);
        workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>()).Returns((TicketWorkflow?)null);

        var projects = Substitute.For<IHelpDeskProjectRepository>();
        projects.GetActiveListAsync(Arg.Any<CancellationToken>()).Returns([project]);
        projects.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Guid>() == project.Id ? project : null);
        var access = Substitute.For<IHelpDeskProjectAccessChecker>();
        access.GetScopeAsync(Arg.Any<CancellationToken>()).Returns(HelpDeskProjectAccessScope.Unrestricted);
        var guard = new TicketProjectSelectionGuard(projects, access);

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(Guid.NewGuid());
        currentUser.IsAuthenticated.Returns(true);
        var tenant = Substitute.For<ICurrentTenant>();
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc));

        var services = new ServiceCollection();
        services.AddSingleton(workflows);
        services.AddSingleton(currentUser);
        services.AddSingleton(tenant);
        services.AddSingleton(clock);
        services.AddSingleton(guard);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton<IAuthorizationService>(new DenyAuthorization());
        TicketIssueServiceStubs.Add(services, tickets);
        var provider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        app.LazyServiceProvider = provider;
        manager.LazyServiceProvider = provider;
        return new HarnessResult(app, tickets);
    }

    private sealed record HarnessResult(TicketAppService App, ITicketRepository Tickets);

    private sealed class DenyAuthorization : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(AuthorizationResult.Failed());
    }
}
