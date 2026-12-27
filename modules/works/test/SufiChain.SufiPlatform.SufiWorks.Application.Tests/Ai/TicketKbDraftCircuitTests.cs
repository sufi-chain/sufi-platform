using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ai;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Hooshvare;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.ETOs;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

/// <summary>
/// HDK-30. A confirmed KB draft finishes after the circuit token is cancelled or the scope is disposed.
/// </summary>
public class TicketKbDraftCircuitTests
{
    [Fact]
    public async Task CreateKbDraft_CircuitCanceledMidSend_StillPublishesKbDraftReady()
    {
        var ticket = ResolvedTicket();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (call.Arg<CancellationToken>().IsCancellationRequested)
                {
                    throw new OperationCanceledException(call.Arg<CancellationToken>());
                }

                return new HooshvareRuntimeResultDto { Message = "## Draft" };
            });
        var bus = Substitute.For<IDistributedEventBus>();
        var app = Service(ticket, runtime, bus);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        var dto = await app.CreateKbDraftFromTicketAsync(new CreateKbDraftFromTicketInput
        {
            TicketId = ticket.Id,
            ProjectId = ticket.ProjectId ?? Guid.Empty
        }, cancelled.Token);

        dto.Content.ShouldBe("## Draft");
        await bus.Received(1).PublishAsync(
            Arg.Is<TicketKbDraftReadyEto>(published => published.DraftText == "## Draft" && published.TicketId == ticket.Id),
            Arg.Any<bool>(),
            Arg.Any<bool>());
    }

    [Fact]
    public async Task CreateKbDraft_DisposedScope_DoesNotFailTheCompletedDraft()
    {
        var ticket = ResolvedTicket();
        var calls = 0;
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                calls++;
                if (calls == 1)
                {
                    throw new ObjectDisposedException("LifetimeScope");
                }

                return new HooshvareRuntimeResultDto { Message = "## Kept" };
            });
        var bus = Substitute.For<IDistributedEventBus>();
        var app = Service(ticket, runtime, bus);

        var dto = await app.CreateKbDraftFromTicketAsync(new CreateKbDraftFromTicketInput
        {
            TicketId = ticket.Id,
            ProjectId = ticket.ProjectId ?? Guid.Empty
        });

        dto.Content.ShouldBe("## Kept");
        calls.ShouldBe(2);
        await bus.Received(1).PublishAsync(
            Arg.Is<TicketKbDraftReadyEto>(published => published.DraftText == "## Kept"),
            Arg.Any<bool>(),
            Arg.Any<bool>());
    }

    [Fact]
    public async Task CreateKbDraft_EmptyModelText_DoesNotPublishADraft()
    {
        var ticket = ResolvedTicket();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "  " });
        var bus = Substitute.For<IDistributedEventBus>();
        var app = Service(ticket, runtime, bus);

        var error = await Should.ThrowAsync<BusinessException>(() => app.CreateKbDraftFromTicketAsync(
            new CreateKbDraftFromTicketInput
            {
                TicketId = ticket.Id,
                ProjectId = ticket.ProjectId ?? Guid.Empty
            }));

        error.Code.ShouldBe(TicketingErrorCodes.KbDraftEmpty);
        await bus.DidNotReceive().PublishAsync(
            Arg.Any<TicketKbDraftReadyEto>(),
            Arg.Any<bool>(),
            Arg.Any<bool>());
    }

    private static Ticket ResolvedTicket()
    {
        var ticket = new Ticket(
            Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
            "HD-30",
            "Reset link",
            "The link expired",
            TicketPriority.Normal,
            Guid.NewGuid(),
            null,
            null,
            DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid),
            Guid.NewGuid());
        var now = new DateTime(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc);
        ticket.Assign(Guid.NewGuid(), null, now);
        ticket.Start(now);
        ticket.Resolve("sent a new link", Guid.NewGuid(), now);
        return ticket;
    }

    private static TicketKbDraftAppService Service(Ticket ticket, IHooshvareRuntimeAppService runtime, IDistributedEventBus bus)
    {
        var tickets = Substitute.For<ITicketRepository>();
        tickets.FindAsync(ticket.Id, true, Arg.Any<CancellationToken>()).Returns(ticket);
        tickets.UpdateAsync(Arg.Any<Ticket>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(ticket);
        var app = new TicketKbDraftAppService(tickets, bus, runtime, new ReadySelector());
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 11, 28, 1, 0, 0, DateTimeKind.Utc));
        var user = Substitute.For<ICurrentUser>();
        user.Id.Returns(Guid.NewGuid());
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(features);
        services.AddSingleton(clock);
        services.AddSingleton(user);
        services.AddSingleton<IGuidGenerator>(SimpleGuidGenerator.Instance);
        app.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return app;
    }

    private sealed class ReadySelector : TicketAiHooshvareSelector
    {
        public ReadySelector()
            : base(
                Substitute.For<IHelpDeskAiWorkspaceResolver>(),
                Substitute.For<IPlatformHooshvareResolver>(),
                NullLogger<TicketAiHooshvareSelector>.Instance)
        {
        }

        public override Task<TicketAiHooshvareSelection> SelectAsync(
            Guid? projectId,
            string fallbackKey,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(TicketAiHooshvareSelection.Ready(Guid.Parse("11111111-1111-1111-1111-111111111111")));
    }
}
