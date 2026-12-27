using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Automation;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Intake;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Presence;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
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
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Agents;

/// <summary>
/// HDT-05. An admin can change an agent's open-ticket limit. Claim uses that limit.
/// Zero and negative values stay on the default of 10. The claim rule itself is unchanged.
/// </summary>
public class AgentCapacityTests
{
    [Fact]
    public async Task AgentCapacity_Set_ThenClaimRespectsNewLimit()
    {
        var agentId = Guid.NewGuid();
        var harness = Harness(agentId, granted: true, openTickets: 1);
        var ticket = new Ticket(
            Guid.NewGuid(),
            "HD-9",
            "Support request",
            "Private body",
            TicketPriority.Normal,
            Guid.NewGuid(),
            "requester@example.com",
            tenantId: null,
            workflow: DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid));
        harness.Tickets.GetAsync(ticket.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(ticket);
        harness.Tickets.UpdateAsync(Arg.Any<Ticket>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<Ticket>());

        await harness.Capacity.SetAsync(new SetAgentCapacityInput { UserId = agentId, MaxOpenTickets = 1 });
        var refused = await Should.ThrowAsync<BusinessException>(() => harness.TicketsApp.ClaimAsync(ticket.Id));
        refused.Code.ShouldBe(TicketingErrorCodes.AssigneeCapacityExceeded);

        await harness.Capacity.SetAsync(new SetAgentCapacityInput { UserId = agentId, MaxOpenTickets = 2 });
        var claimed = await harness.TicketsApp.ClaimAsync(ticket.Id);
        claimed.AssignedAgentId.ShouldBe(agentId);
    }

    [Fact]
    public async Task AgentCapacity_SetZero_FallsBackToDefault()
    {
        var agentId = Guid.NewGuid();
        var harness = Harness(agentId, granted: true, openTickets: 0);

        var saved = await harness.Capacity.SetAsync(new SetAgentCapacityInput
        {
            UserId = agentId,
            MaxOpenTickets = 0
        });

        saved.MaxOpenTickets.ShouldBe(TicketingConsts.DefaultAgentCapacity);
        var again = await harness.Capacity.SetAsync(new SetAgentCapacityInput
        {
            UserId = agentId,
            MaxOpenTickets = -3
        });
        again.MaxOpenTickets.ShouldBe(TicketingConsts.DefaultAgentCapacity);
    }

    [Fact]
    public async Task AgentCapacity_RequiresAdminPermission()
    {
        var harness = Harness(Guid.NewGuid(), granted: false, openTickets: 0);

        await Should.ThrowAsync<AbpAuthorizationException>(() =>
            harness.Capacity.SetAsync(new SetAgentCapacityInput
            {
                UserId = Guid.NewGuid(),
                MaxOpenTickets = 2
            }));
        await harness.Capacities.DidNotReceiveWithAnyArgs().InsertAsync(default!, default, default);
    }

    private static HarnessResult Harness(Guid agentId, bool granted, int openTickets)
    {
        var rows = new List<AgentCapacity>();
        var capacities = Substitute.For<IAgentCapacityRepository>();
        capacities.FindByUserAsync(Arg.Any<Guid>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(call => rows.FirstOrDefault(row => row.UserId == call.Arg<Guid>()));
        capacities.InsertAsync(Arg.Any<AgentCapacity>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var row = call.Arg<AgentCapacity>();
                rows.Add(row);
                return row;
            });
        capacities.UpdateAsync(Arg.Any<AgentCapacity>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<AgentCapacity>());

        var tickets = Substitute.For<ITicketRepository>();
        tickets.GetOpenCountByAgentAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(openTickets);
        var users = Substitute.For<IIdentityUserRepository>();
        users.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns((IdentityUser?)null);
        users.GetListAsync(Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns([]);
        users.GetListByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns([]);

        var presence = new DefaultPresenceService(
            Substitute.For<IAgentStatusRepository>(),
            capacities,
            tickets,
            Substitute.For<IOuMemberResolver>(),
            SimpleGuidGenerator.Instance,
            Substitute.For<IClock>());
        var manager = new TicketManager(Substitute.For<ITicketNumberGenerator>());
        var orchestrator = Substitute.For<ITicketAutomationOrchestrator>();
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
        var ticketApp = new TicketAppService(
            tickets,
            manager,
            orchestrator,
            presence,
            unitOfWorkManager,
            users,
            Substitute.For<TicketIntakeAttacher>(
                catalog,
                Substitute.For<IRepository<TicketIntakeDraft, Guid>>(),
                Substitute.For<ICurrentUser>()));
        var capacityApp = new AgentCapacityAppService(capacities, tickets, users);

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.Id.Returns(agentId);
        currentUser.IsAuthenticated.Returns(true);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(DateTime.UtcNow);
        var authorization = new PolicyAuthorizationService(
            granted ? [TicketingPermissions.ManageAgentPresence] : []);

        var services = new ServiceCollection();
        services.AddSingleton(currentUser);
        services.AddSingleton(tenant);
        services.AddSingleton(clock);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton<IAuthorizationService>(authorization);
        services.AddSingleton<IAbpAuthorizationService>(authorization);
        var provider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        ticketApp.LazyServiceProvider = provider;
        capacityApp.LazyServiceProvider = provider;
        manager.LazyServiceProvider = provider;
        return new HarnessResult(capacityApp, ticketApp, tickets, capacities);
    }

    private sealed record HarnessResult(
        AgentCapacityAppService Capacity,
        TicketAppService TicketsApp,
        ITicketRepository Tickets,
        IAgentCapacityRepository Capacities);

    private sealed class PolicyAuthorizationService : IAbpAuthorizationService
    {
        private readonly HashSet<string> _granted;

        public PolicyAuthorizationService(IEnumerable<string> granted) =>
            _granted = new HashSet<string>(granted, StringComparer.Ordinal);

        public ClaimsPrincipal CurrentPrincipal { get; } = new(new ClaimsIdentity());

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection().BuildServiceProvider();

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Failed());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(_granted.Contains(policyName) ? AuthorizationResult.Success() : AuthorizationResult.Failed());
    }
}
