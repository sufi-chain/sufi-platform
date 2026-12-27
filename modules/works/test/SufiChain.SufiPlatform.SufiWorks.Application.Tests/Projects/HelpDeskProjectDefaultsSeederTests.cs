using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.Calendar.Calendars;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Data;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Sla;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Projects;

public class HelpDeskProjectDefaultsSeederTests
{
    [Fact]
    public async Task Ensure_CopiesTenantTemplate_AndIsIdempotent()
    {
        var projectId = Guid.NewGuid();
        var templateStatusId = Guid.NewGuid();
        var template = new TicketWorkflow(Guid.NewGuid(), null, "Service desk", null, true);
        var status = new TicketWorkflowStatus(
            templateStatusId, null, template.Id, "open", 0, "#112233",
            true, false, false, false, false, true, "TicketStatus:Open");
        status.Rename(
            new TicketWorkflowLocalizedText { En = "Open", Fa = "باز" },
            new TicketWorkflowLocalizedText { En = "Open" });
        template.AddStatus(status);
        template.AddTransition(new TicketWorkflowTransition(
            Guid.NewGuid(), null, template.Id, templateStatusId, templateStatusId, "Start", null));

        var stored = new Dictionary<Guid, TicketWorkflow>();
        var workflows = Substitute.For<ITicketWorkflowRepository>();
        workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>()).Returns(template);
        workflows.FindDefaultForProjectAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => stored.TryGetValue(call.Arg<Guid>(), out var found) ? found : null);
        workflows.InsertAsync(Arg.Any<TicketWorkflow>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var workflow = call.Arg<TicketWorkflow>();
                stored[workflow.ProjectId!.Value] = workflow;
                return workflow;
            });

        var seeder = WorkflowSeeder(workflows);
        var first = await seeder.EnsureAsync(projectId, tenantId: null);
        var second = await seeder.EnsureAsync(projectId, tenantId: null);

        second.Id.ShouldBe(first.Id);
        await workflows.Received(1).InsertAsync(Arg.Any<TicketWorkflow>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        first.ProjectId.ShouldBe(projectId);
        first.IsDefault.ShouldBeTrue();
        first.Name.ShouldBe("Service desk");
        var copied = first.Statuses.Single();
        copied.Id.ShouldNotBe(templateStatusId);
        copied.Key.ShouldBe("open");
        copied.Name.En.ShouldBe("Open");
        copied.Name.Fa.ShouldBe("باز");
        copied.IsInitial.ShouldBeTrue();
        first.Transitions.Single().Name.ShouldBe("Start");
        first.Transitions.Single().FromStatusId.ShouldBe(copied.Id);
    }

    [Fact]
    public async Task Ensure_WithoutTemplate_BuildsTheDefaultServiceWorkflow()
    {
        TicketWorkflow? inserted = null;
        var workflows = Substitute.For<ITicketWorkflowRepository>();
        workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>()).Returns((TicketWorkflow?)null);
        workflows.FindDefaultForProjectAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((TicketWorkflow?)null);
        workflows.InsertAsync(Arg.Any<TicketWorkflow>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => inserted = call.Arg<TicketWorkflow>());

        var projectId = Guid.NewGuid();
        var workflow = await WorkflowSeeder(workflows).EnsureAsync(projectId, tenantId: null);

        workflow.ProjectId.ShouldBe(projectId);
        workflow.Name.ShouldBe(TicketWorkflow.DefaultName);
        workflow.InitialStatus.Key.ShouldBe(TicketWorkflowStatusKeys.New);
        inserted.ShouldBe(workflow);
    }

    [Fact]
    public async Task DefaultsSeeder_RunsWorkflowThenContributors()
    {
        var calls = new List<string>();
        var workflows = Substitute.For<ITicketWorkflowRepository>();
        workflows.FindDefaultForProjectAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((TicketWorkflow?)null);
        workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>()).Returns((TicketWorkflow?)null);
        workflows.InsertAsync(Arg.Any<TicketWorkflow>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                calls.Add("workflow");
                return call.Arg<TicketWorkflow>();
            });
        var contributor = new RecordingContributor(calls);
        var seeder = new HelpDeskProjectDefaultsSeeder(WorkflowSeeder(workflows), [contributor]);

        var projectId = Guid.NewGuid();
        await seeder.EnsureAsync(projectId, "Desk", tenantId: null);

        calls.ShouldBe(new[] { "workflow", "contributor" });
        contributor.Last!.ProjectId.ShouldBe(projectId);
        contributor.Last.ProjectName.ShouldBe("Desk");
    }

    [Fact]
    public async Task Create_baseline_asks_for_sla_routing_and_queues_and_inserts_the_workflow()
    {
        var projectId = Guid.NewGuid();
        var baseline = Substitute.For<TicketingBaselineService>(
            SimpleGuidGenerator.Instance,
            Substitute.For<ICurrentTenant>(),
            Substitute.For<IHelpDeskProjectRepository>(),
            Substitute.For<IOrganizationUnitRepository>(),
            null,
            null,
            Substitute.For<IIdentityUserRepository>(),
            Substitute.For<ICalendarRepository>(),
            null,
            Substitute.For<ISlaPolicyRepository>(),
            Substitute.For<IRoutingRuleRepository>(),
            Substitute.For<IWorkQueueRepository>(),
            Substitute.For<IPriorityRuleRepository>(),
            Substitute.For<ITicketWorkflowRepository>());
        baseline.EnsureProjectAsync(projectId, "Desk", null, Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        TicketWorkflow? workflow = null;
        var workflows = Substitute.For<ITicketWorkflowRepository>();
        workflows.FindDefaultForProjectAsync(projectId, Arg.Any<CancellationToken>()).Returns((TicketWorkflow?)null);
        workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>()).Returns((TicketWorkflow?)null);
        workflows.InsertAsync(Arg.Any<TicketWorkflow>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => workflow = call.Arg<TicketWorkflow>());
        var created = new HelpDeskProjectCreatedBaseline(baseline, new HelpDeskProjectDefaultsSeeder(
            WorkflowSeeder(workflows),
            Array.Empty<IHelpDeskProjectDefaultsContributor>()));

        await created.EnsureAsync(projectId, "Desk", tenantId: null);

        await baseline.Received(1).EnsureProjectAsync(projectId, "Desk", null, Arg.Any<CancellationToken>());
        workflow.ShouldNotBeNull();
        workflow!.ProjectId.ShouldBe(projectId);
        workflow.IsDefault.ShouldBeTrue();
        workflow.Statuses.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task Backfill_SeedsEachProjectInTheTenant()
    {
        var tenantId = Guid.NewGuid();
        var here = new HelpDeskProject(Guid.NewGuid(), "Here", "here", tenantId);
        var also = new HelpDeskProject(Guid.NewGuid(), "Also", "also", tenantId);
        var elsewhere = new HelpDeskProject(Guid.NewGuid(), "Elsewhere", "elsewhere", Guid.NewGuid());
        var projects = Substitute.For<IHelpDeskProjectRepository>();
        projects.GetListAsync().Returns([here, also, elsewhere]);

        var defaults = Substitute.For<HelpDeskProjectDefaultsSeeder>(
            new ProjectDefaultWorkflowSeeder(Substitute.For<ITicketWorkflowRepository>()),
            Array.Empty<IHelpDeskProjectDefaultsContributor>());
        defaults.EnsureAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());
        var contributor = new HelpDeskProjectDefaultsDataSeedContributor(projects, defaults, tenant);

        await contributor.SeedAsync(new DataSeedContext(tenantId));
        await contributor.SeedAsync(new DataSeedContext(tenantId));

        await defaults.Received(2).EnsureAsync(here.Id, here.Name, tenantId, Arg.Any<CancellationToken>());
        await defaults.Received(2).EnsureAsync(also.Id, also.Name, tenantId, Arg.Any<CancellationToken>());
        await defaults.DidNotReceive().EnsureAsync(elsewhere.Id, Arg.Any<string>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>());
    }

    private static ProjectDefaultWorkflowSeeder WorkflowSeeder(ITicketWorkflowRepository workflows)
    {
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Change(Arg.Any<Guid?>()).Returns(Substitute.For<IDisposable>());
        var services = new ServiceCollection();
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        services.AddSingleton(tenant);
        var seeder = new ProjectDefaultWorkflowSeeder(workflows)
        {
            LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider())
        };
        return seeder;
    }

    private sealed class RecordingContributor : IHelpDeskProjectDefaultsContributor
    {
        private readonly List<string> _calls;

        public RecordingContributor(List<string> calls) => _calls = calls;

        public HelpDeskProjectDefaultsRequest? Last { get; private set; }

        public Task EnsureAsync(HelpDeskProjectDefaultsRequest request, CancellationToken cancellationToken = default)
        {
            Last = request;
            _calls.Add("contributor");
            return Task.CompletedTask;
        }
    }
}
