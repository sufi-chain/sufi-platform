using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;

public class SlaPolicySaveTests
{
    [Fact]
    public void Editor_shows_the_stored_target_and_save_writes_those_fields()
    {
        var targets = new List<SlaTargetInputDto>
        {
            new()
            {
                Priority = TicketPriority.Normal,
                ResponseMinutes = 240,
                ResolutionMinutes = 1440
            },
            new()
            {
                Priority = TicketPriority.High,
                ResponseMinutes = 15,
                ResolutionMinutes = 240
            }
        };

        var priority = SlaTargetInputEditor.SelectPriority(targets);
        priority.ShouldBe(TicketPriority.Normal);
        var shown = SlaTargetInputEditor.Read(targets, priority);
        shown.ResponseMinutes.ShouldBe(240);
        shown.ResolutionMinutes.ShouldBe(1440);

        SlaTargetInputEditor.ApplyVisibleFields(targets, priority, responseMinutes: 60, resolutionMinutes: 480);

        targets.Single(target => target.Priority == TicketPriority.Normal).ResponseMinutes.ShouldBe(60);
        targets.Single(target => target.Priority == TicketPriority.Normal).ResolutionMinutes.ShouldBe(480);
        targets.Single(target => target.Priority == TicketPriority.High).ResolutionMinutes.ShouldBe(240);
    }

    [Fact]
    public async Task Update_persists_project_sla_targets_across_reload()
    {
        var projectId = Guid.NewGuid();
        var policy = new SlaPolicy(Guid.NewGuid(), null, "Project SLA", Guid.NewGuid(), 80, projectId);
        policy.SetTarget(Guid.NewGuid(), TicketPriority.Normal, 240, 1440);
        policy.SetTarget(Guid.NewGuid(), TicketPriority.High, 15, 240);

        var repository = Substitute.For<ISlaPolicyRepository>();
        repository.GetAsync(policy.Id, Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(policy);
        repository.UpdateAsync(Arg.Any<SlaPolicy>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<SlaPolicy>());
        repository.GetListAsync(true, Arg.Any<CancellationToken>())
            .Returns(_ => [policy]);

        var service = new SlaPolicyAppService(repository);
        service.LazyServiceProvider = CreateLazyGuidGenerator();

        var edited = new List<SlaTargetInputDto>
        {
            new()
            {
                Priority = TicketPriority.Normal,
                ResponseMinutes = 240,
                ResolutionMinutes = 1440
            },
            new()
            {
                Priority = TicketPriority.High,
                ResponseMinutes = 15,
                ResolutionMinutes = 240
            }
        };
        SlaTargetInputEditor.ApplyVisibleFields(edited, TicketPriority.Normal, 90, 600);

        await service.UpdateAsync(policy.Id, new UpdateSlaPolicyDto
        {
            Name = policy.Name,
            CalendarId = policy.CalendarId,
            AtRiskPercent = policy.AtRiskPercent,
            ProjectId = projectId,
            IsActive = true,
            Targets = edited
        });

        var reloaded = await service.GetListAsync(new GetSlaPoliciesInput
        {
            ProjectId = projectId,
            MaxResultCount = 10
        });

        var saved = reloaded.Items.Single();
        saved.ProjectId.ShouldBe(projectId);
        saved.Targets.Single(target => target.Priority == TicketPriority.Normal).ResponseMinutes.ShouldBe(90);
        saved.Targets.Single(target => target.Priority == TicketPriority.Normal).ResolutionMinutes.ShouldBe(600);
        saved.Targets.Single(target => target.Priority == TicketPriority.High).ResponseMinutes.ShouldBe(15);
        saved.Targets.Single(target => target.Priority == TicketPriority.High).ResolutionMinutes.ShouldBe(240);
    }

    private static IAbpLazyServiceProvider CreateLazyGuidGenerator()
    {
        var guids = Substitute.For<IGuidGenerator>();
        guids.Create().Returns(_ => Guid.NewGuid());
        var lazy = Substitute.For<IAbpLazyServiceProvider>();
        lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guids);
        lazy.LazyGetService<IGuidGenerator>().Returns(guids);
        lazy.LazyGetService(typeof(IGuidGenerator), Arg.Any<Func<IServiceProvider, object>>())
            .Returns(guids);
        return lazy;
    }
}
