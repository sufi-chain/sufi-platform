using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiWorks.Ai;
using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Search;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Xunit;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

/// <summary>
/// HV-37. Suggest reply must not paste a tool-call JSON blob into the draft.
/// </summary>
public class TicketSuggestReplyToolTextTests
{
    [Fact]
    public async Task SuggestReply_ToolCallInMessage_IsNotCopiedToSuggestion()
    {
        var ticket = Ticket();
        var runtime = Runtime("""Thanks for waiting. { "search": "نمای پشتیبانی" }""");
        var app = Service(ticket, runtime, Search());

        var dto = await app.SuggestReplyAsync(ticket.Id);

        dto.Available.ShouldBeTrue();
        dto.Suggestion.ShouldBe("Thanks for waiting.");
        dto.Suggestion.ShouldNotContain("search");
    }

    [Fact]
    public async Task SuggestReply_WhenToolsOffered_ExecutesToolsAndReturnsGroundedOrCleanReply()
    {
        var ticket = Ticket();
        var runtime = Runtime("""{ "search": "نمای پشتیبانی" }""");
        var search = Search(new KBSearchResultDto { Title = "Support view", Snippet = "Open the support view from the menu." });
        var app = Service(ticket, runtime, search);

        var dto = await app.SuggestReplyAsync(ticket.Id);

        dto.Available.ShouldBeTrue();
        dto.UsedRag.ShouldBeTrue();
        dto.Suggestion.ShouldContain("Support view");
        dto.Suggestion.ShouldNotContain("search");
        dto.Citations.Count.ShouldBe(1);
        dto.Citations[0].Title.ShouldBe("Support view");
        await search.Received(1).SearchAsync(
            Arg.Is<KBSearchInput>(input => input.Query == "نمای پشتیبانی"));
    }

    [Fact]
    public async Task SuggestReply_ModelWithoutToolSupport_DoesNotAdvertiseTools()
    {
        var ticket = Ticket();
        HooshvareRuntimeRequestDto? sent = null;
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Do<HooshvareRuntimeRequestDto>(request => sent = request), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = "Please restart the printer.", UsedRag = false });
        var app = Service(ticket, runtime, Search());

        await app.SuggestReplyAsync(ticket.Id);

        sent.ShouldNotBeNull();
        sent!.Message.ShouldNotContain("\"tools\"");
        sent.Message.ShouldNotContain("function");
        sent.Message.ShouldContain("Do not call tools");
        (sent.MetadataJson ?? string.Empty).ShouldNotContain("\"tools\"");
    }

    [Fact]
    public async Task SuggestReply_NoRag_SetsUsedRagFalse_WithoutToolJson()
    {
        var ticket = Ticket();
        var runtime = Runtime("Please restart the printer.", usedRag: false);
        var app = Service(ticket, runtime, Search());

        var dto = await app.SuggestReplyAsync(ticket.Id);

        dto.Available.ShouldBeTrue();
        dto.UsedRag.ShouldBeFalse();
        dto.Suggestion.ShouldBe("Please restart the printer.");
    }

    [Fact]
    public async Task SuggestReply_NoSearchHit_IsUnavailableInsteadOfABlankReply()
    {
        var ticket = Ticket();
        var runtime = Runtime("""{ "search": "ticket" }""");
        var app = Service(ticket, runtime, Search());

        var dto = await app.SuggestReplyAsync(ticket.Id);

        dto.Available.ShouldBeFalse();
        dto.UnavailableReasonCode.ShouldBe(TicketingErrorCodes.SuggestReplyNoMatch);
        dto.Suggestion.ShouldBeEmpty();
        dto.Citations.ShouldBeEmpty();
    }

    private static Ticket Ticket()
    {
        var id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        return new Ticket(id, "HD-37", "Support view", "Where is it?", TicketPriority.Normal, Guid.NewGuid(), null, null, DefaultServiceWorkflowFactory.Create(null, Guid.NewGuid), Guid.NewGuid());
    }

    private static IHooshvareRuntimeAppService Runtime(string message, bool usedRag = false)
    {
        var runtime = Substitute.For<IHooshvareRuntimeAppService>();
        runtime.SendAsync(Arg.Any<HooshvareRuntimeRequestDto>(), Arg.Any<CancellationToken>())
            .Returns(new HooshvareRuntimeResultDto { Message = message, UsedRag = usedRag });
        return runtime;
    }

    private static IKBSearchAppService Search(params KBSearchResultDto[] hits)
    {
        var search = Substitute.For<IKBSearchAppService>();
        search.SearchAsync(Arg.Any<KBSearchInput>())
            .Returns(new SufiChain.SufiPlatform.Application.Dtos.PagedResultDto<KBSearchResultDto>(hits.Length, hits));
        return search;
    }

    private static TicketAiAppService Service(Ticket ticket, IHooshvareRuntimeAppService runtime, IKBSearchAppService search)
    {
        var tickets = Substitute.For<ITicketRepository>();
        tickets.FindAsync(ticket.Id, true, Arg.Any<CancellationToken>()).Returns(ticket);
        var app = new TicketAiAppService(
            tickets,
            runtime,
            Substitute.For<IPlatformHooshvareResolver>(),
            new ReadySelector());
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(Arg.Any<string>()).Returns(true);
        var services = new ServiceCollection();
        services.AddSingleton(features);
        services.AddSingleton(search);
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
