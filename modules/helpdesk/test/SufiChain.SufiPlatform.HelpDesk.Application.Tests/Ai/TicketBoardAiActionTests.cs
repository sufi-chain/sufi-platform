using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Ai;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

public class TicketBoardAiActionTests
{
    [Fact]
    public async Task Feature_Off_Does_Not_Call_The_Hooshvare()
    {
        var ticket = Ticket();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        var app = Service(ticket, runtime, enabled: false);

        var draft = await app.DraftReplyAsync(ticket.Id);
        var split = await app.SplitIntoSubtasksAsync(ticket.Id);
        var labels = await app.SuggestAssigneeAndLabelsAsync(ticket.Id);

        draft.Available.ShouldBeFalse();
        split.Available.ShouldBeFalse();
        labels.Available.ShouldBeFalse();
        draft.UnavailableReasonCode.ShouldBe(TicketingErrorCodes.AiFeatureDisabled);
        await runtime.DidNotReceive().SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DraftReply_Uses_The_Existing_Send_Path()
    {
        var ticket = Ticket();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "We are looking at the printer.", UsedRag = false });
        var app = Service(ticket, runtime, enabled: true);

        var draft = await app.DraftReplyAsync(ticket.Id);

        draft.Available.ShouldBeTrue();
        draft.Suggestion.ShouldBe("We are looking at the printer.");
        await runtime.Received(1).SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Split_Parses_One_Title_Per_Line()
    {
        var ticket = Ticket();
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "1. Check the tray\n- Clear the jam\nClear the jam\n" });
        var app = Service(ticket, runtime, enabled: true);

        var split = await app.SplitIntoSubtasksAsync(ticket.Id);

        split.Available.ShouldBeTrue();
        split.Titles.ShouldBe(new[] { "Check the tray", "Clear the jam" });
    }

    [Fact]
    public void Parser_Drops_Blank_Lines_And_Keeps_Plain_Titles()
    {
        TicketAiSubtaskTitles.Parse("  \n* Reset the queue\n2) Call the site\n").ShouldBe(new[] { "Reset the queue", "Call the site" });
    }

    private static Ticket Ticket()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        return new Ticket(id, "HD-37", "Support view", "Where is it?", TicketPriority.Normal, Guid.NewGuid(), null, null, DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid), Guid.NewGuid());
    }

    private static TicketAiAppService Service(Ticket ticket, IHooshvareRuntimeAppService runtime, bool enabled)
    {
        var tickets = Substitute.For<ITicketRepository>();
        tickets.FindAsync(ticket.Id, true, Arg.Any<CancellationToken>()).Returns(ticket);
        var app = new TicketAiAppService(
            tickets,
            runtime,
            Substitute.For<IPlatformHooshvareResolver>(),
            new ReadySelector());
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(enabled);
        var services = new ServiceCollection();
        services.AddSingleton<IFeatureChecker>(features);
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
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
