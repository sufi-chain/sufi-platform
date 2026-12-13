using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Sla;

public class SlaPolicyListTests
{
    [Fact]
    public async Task GetList_returns_targets_loaded_with_the_policy()
    {
        var projectId = Guid.NewGuid();
        var policy = new SlaPolicy(Guid.NewGuid(), null, "Business hours", Guid.NewGuid(), 80, projectId);
        policy.SetTarget(Guid.NewGuid(), TicketPriority.High, 15, 240);

        var repository = Substitute.For<ISlaPolicyRepository>();
        repository.GetListAsync(true, Arg.Any<CancellationToken>())
            .Returns([policy]);

        var service = new SlaPolicyAppService(repository);
        var result = await service.GetListAsync(new GetSlaPoliciesInput
        {
            ProjectId = projectId,
            MaxResultCount = 10
        });

        result.TotalCount.ShouldBe(1);
        var target = result.Items.Single().Targets.Single();
        target.Priority.ShouldBe(TicketPriority.High);
        target.ResponseMinutes.ShouldBe(15);
        target.ResolutionMinutes.ShouldBe(240);
        await repository.Received(1).GetListAsync(true, Arg.Any<CancellationToken>());
    }
}
