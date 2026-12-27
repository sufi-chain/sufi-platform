using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Xunit;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing;

public class TicketProjectKeyNumberTests
{
    [Fact]
    public async Task GenerateForProject_UsesItsOwnCounter()
    {
        var crm = Guid.NewGuid();
        var sup = Guid.NewGuid();
        var sequences = Substitute.For<IProjectTicketNumberSequenceRepository>();
        sequences.GetNextNumberAsync(null, crm, Arg.Any<CancellationToken>()).Returns(1L, 2L);
        sequences.GetNextNumberAsync(null, sup, Arg.Any<CancellationToken>()).Returns(1L);
        var generator = new TicketNumberGenerator(
            Substitute.For<ITicketNumberSequenceRepository>(),
            sequences);
        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var services = new ServiceCollection();
        services.AddSingleton(tenant);
        generator.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        (await generator.GenerateForProjectAsync("CRM", crm)).ShouldBe("CRM-1");
        (await generator.GenerateForProjectAsync("CRM", crm)).ShouldBe("CRM-2");
        (await generator.GenerateForProjectAsync("sup", sup)).ShouldBe("SUP-1");
    }

    [Fact]
    public async Task Create_ProjectWithKey_UsesProjectNumber()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Crm", "crm");
        project.SetKey("CRM");
        var ticket = await CreateAsync(project);

        ticket.Number.ShouldBe("CRM-1");
    }

    [Fact]
    public async Task Create_ProjectWithoutKey_KeepsTenantPrefix()
    {
        var project = new HelpDeskProject(Guid.NewGuid(), "Desk", "desk");
        var ticket = await CreateAsync(project);

        ticket.Number.ShouldBe("HD-4");
    }

    [Fact]
    public async Task Create_WithoutProject_KeepsTenantPrefix()
    {
        var ticket = await CreateAsync(null);

        ticket.Number.ShouldBe("HD-4");
    }

    private static async Task<Tickets.Ticket> CreateAsync(HelpDeskProject? project)
    {
        var numbers = Substitute.For<ITicketNumberGenerator>();
        numbers.GenerateAsync(Arg.Any<CancellationToken>()).Returns("HD-4");
        numbers.GenerateForProjectAsync(Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns("CRM-1");
        var manager = new TicketManager(numbers);

        var workflow = new TicketWorkflow(Guid.NewGuid(), null, "Desk", project?.Id, true);
        workflow.AddStatus(new TicketWorkflowStatus(
            Guid.NewGuid(), null, workflow.Id, "open", 0, "#2563eb",
            true, false, false, false, false, true, null));
        var workflows = Substitute.For<ITicketWorkflowRepository>();
        workflows.FindDefaultForProjectAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(workflow);
        workflows.FindDefaultTemplateAsync(Arg.Any<CancellationToken>()).Returns(workflow);

        var projects = Substitute.For<IHelpDeskProjectRepository>();
        projects.FindAsync(Arg.Any<Guid>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => project != null && call.Arg<Guid>() == project.Id ? project : null);

        var tenant = Substitute.For<ICurrentTenant>();
        tenant.Id.Returns((Guid?)null);
        var services = new ServiceCollection();
        services.AddSingleton(workflows);
        services.AddSingleton(projects);
        services.AddSingleton(tenant);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        manager.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());

        return await manager.CreateAsync("Subject", "A ticket body that is long enough.", Tickets.TicketPriority.Normal, null, projectId: project?.Id);
    }
}
