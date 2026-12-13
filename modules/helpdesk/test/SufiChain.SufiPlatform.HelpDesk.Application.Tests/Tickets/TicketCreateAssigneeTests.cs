using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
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
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

/// <summary>
/// HDT-05 / QA §13.115. New ticket can set an assignee only when the caller can assign.
/// Manual assign still uses the existing pool and does not apply the claim capacity rule.
/// </summary>
public class TicketCreateAssigneeTests
{
    [Fact]
    public async Task Create_WithAssignee_RequiresAssignPermission_AndAssigns()
    {
        var agentId = Guid.NewGuid();
        var denied = Harness(agentId, granted: false);
        await Should.ThrowAsync<AbpAuthorizationException>(() => denied.App.CreateAsync(Input(agentId)));
        await denied.Tickets.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);

        var granted = Harness(agentId, granted: true);
        var created = await granted.App.CreateAsync(Input(agentId));
        created.AssignedAgentId.ShouldBe(agentId);
    }

    private static CreateTicketInput Input(Guid agentId) => new()
    {
        Subject = "Printer is down",
        Description = "It stopped this morning",
        AssignedAgentId = agentId
    };

    private static HarnessResult Harness(Guid agentId, bool granted)
    {
        var agent = new IdentityUser(agentId, "agent", "agent@example.com", tenantId: null);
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
        tickets.UpdateAsync(Arg.Any<Ticket>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Ticket>());

        var users = Substitute.For<IIdentityUserRepository>();
        users.FindAsync(agentId, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(agent);
        users.GetListAsync(maxResultCount: 200).Returns([agent]);
        users.GetListByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([agent]);

        var numbers = Substitute.For<ITicketNumberGenerator>();
        numbers.GenerateAsync(Arg.Any<CancellationToken>()).Returns("HD-1");
        var manager = new TicketManager(numbers);
        var orchestrator = Substitute.For<ITicketAutomationOrchestrator>();
        orchestrator.OnTicketCreatedAsync(Arg.Any<TicketAutomationContext>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);
        orchestrator.OnAssignmentChangedAsync(
                Arg.Any<TicketAutomationContext>(),
                Arg.Any<Guid?>(),
                Arg.Any<CancellationToken>())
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
            users,
            attacher);

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(Guid.NewGuid());
        currentUser.IsAuthenticated.Returns(true);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc));
        var authorization = new PolicyAuthorizationService(granted ? [TicketingPermissions.Assign] : []);

        var workflows = Substitute.For<ITicketWorkflowRepository>();
        workflows.FindDefaultForProjectAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((TicketWorkflow?)null);
        workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>())
            .Returns((TicketWorkflow?)null);
        workflows.InsertAsync(Arg.Any<TicketWorkflow>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<TicketWorkflow>());

        var services = new ServiceCollection();
        services.AddSingleton(workflows);
        services.AddSingleton(currentUser);
        services.AddSingleton(tenant);
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton<IAuthorizationService>(authorization);
        TicketIssueServiceStubs.Add(services, tickets);
        var provider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        app.LazyServiceProvider = provider;
        manager.LazyServiceProvider = provider;
        return new HarnessResult(app, tickets);
    }

    private sealed record HarnessResult(TicketAppService App, ITicketRepository Tickets);

    private sealed class PolicyAuthorizationService : IAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public PolicyAuthorizationService(IEnumerable<string> granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(_granted.Contains(policyName) ? AuthorizationResult.Success() : AuthorizationResult.Failed());
    }
}
