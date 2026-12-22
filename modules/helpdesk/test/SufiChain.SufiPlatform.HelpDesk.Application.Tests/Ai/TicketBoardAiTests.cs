using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using OptionsFactory = Microsoft.Extensions.Options.Options;
using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Data;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Hooshvare;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Localization;
using Volo.Abp.Timing;
using Xunit;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Ai;

public class TicketBoardAiTests
{
    [Fact]
    public void Board_Tools_Are_Read_And_Require_The_Ai_Permission()
    {
        var tools = typeof(TicketBoardAiMcpAppService)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Select(method => method.GetCustomAttribute<SufiAiMcpToolAttribute>())
            .Where(attribute => attribute != null)
            .ToList();

        tools.Count.ShouldBe(3);
        tools.ShouldAllBe(attribute => attribute!.ReadOnly);
        tools.ShouldAllBe(attribute => attribute!.Effect == AgentActionEffect.Read);
        tools.ShouldAllBe(attribute => attribute!.RequiresPermission);
        tools.ShouldAllBe(attribute => attribute!.PermissionName == TicketingPermissions.UseAiSuggestions);
        tools.Select(attribute => attribute!.Name).ShouldBe(new[]
        {
            HelpDeskBoardHooshvareKeys.Tools.Summarize,
            HelpDeskBoardHooshvareKeys.Tools.FindStuck,
            HelpDeskBoardHooshvareKeys.Tools.SuggestRebalance
        }, ignoreOrder: true);
        foreach (var attribute in tools)
        {
            attribute!.TryGetEffect(out var effect, out _).ShouldBeTrue();
            effect.ShouldBe(AgentActionEffect.Read);
        }
    }

    [Fact]
    public void Analysis_Finds_Overdue_And_Stuck_Cards_Without_Changing_Them()
    {
        var now = new DateTime(2026, 6, 10, 12, 0, 0, DateTimeKind.Utc);
        var overdue = Card("HD-1", now.AddDays(-2), now.AddHours(-1));
        var stuck = Card("HD-2", now.AddDays(-8), null);
        var fresh = Card("HD-3", now.AddHours(-2), now.AddDays(1));
        var snapshot = new TicketBoardAiSnapshot { Cards = [overdue, stuck, fresh] };

        var attention = TicketBoardAiAnalysis.FindStuckOrOverdue(snapshot, now, 7);

        attention.Overdue.Select(card => card.Number).ShouldBe(new[] { "HD-1" });
        attention.Stuck.Select(card => card.Number).ShouldBe(new[] { "HD-2" });
        overdue.AssigneeId.ShouldBeNull();
    }

    [Fact]
    public void Rebalance_Suggests_One_Move_And_Leaves_Assignees_In_Place()
    {
        var busy = Guid.NewGuid();
        var light = Guid.NewGuid();
        var oldest = Card("HD-1", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), null, busy);
        var newer = Card("HD-2", new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc), null, busy);
        var third = Card("HD-3", new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc), null, busy);
        var quiet = Card("HD-4", new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc), null, light);
        var snapshot = new TicketBoardAiSnapshot { Cards = [newer, oldest, third, quiet] };

        var suggestion = TicketBoardAiAnalysis.SuggestRebalance(snapshot);

        var move = suggestion.Moves.ShouldHaveSingleItem();
        move.TicketId.ShouldBe(oldest.TicketId);
        move.FromAssigneeId.ShouldBe(busy);
        move.ToAssigneeId.ShouldBe(light);
        move.FromCount.ShouldBe(3);
        move.ToCount.ShouldBe(1);
        snapshot.Cards.Single(card => card.TicketId == oldest.TicketId).AssigneeId.ShouldBe(busy);
    }

    [Fact]
    public async Task Feature_Off_Does_Not_Read_The_Board()
    {
        var source = Substitute.For<ITicketBoardAiSnapshotSource>();
        var app = Service(source, enabled: false);

        var summary = await app.SummarizeAsync(new TicketBoardAiToolInput { ProjectId = Guid.NewGuid() });

        summary.Available.ShouldBeFalse();
        summary.UnavailableReasonCode.ShouldBe(TicketingErrorCodes.AiFeatureDisabled);
        await source.DidNotReceive().GetAsync(Arg.Any<TicketBoardAiToolInput>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Summarize_Uses_The_Snapshot_Source()
    {
        var projectId = Guid.NewGuid();
        var source = Substitute.For<ITicketBoardAiSnapshotSource>();
        source.GetAsync(Arg.Any<TicketBoardAiToolInput>(), Arg.Any<CancellationToken>())
            .Returns(new TicketBoardAiSnapshot
            {
                ProjectId = projectId,
                Cards = [Card("HD-9", DateTime.UtcNow, null)]
            });
        var app = Service(source, enabled: true);

        var summary = await app.SummarizeAsync(new TicketBoardAiToolInput { ProjectId = projectId });

        summary.Available.ShouldBeTrue();
        summary.CardCount.ShouldBe(1);
        await source.Received(1).GetAsync(
            Arg.Is<TicketBoardAiToolInput>(input => input.ProjectId == projectId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Board_Dastur_Uses_The_Instruction_Word_And_Registers_Read_Tools()
    {
        var fa = HelpDeskBoardHooshvareSeedTexts.Texts.SystemPrompt["fa"];
        fa.ShouldContain("دستور");
        fa.ShouldNotContain("پرامپت");
        fa.ShouldNotContain("فرمان");

        var services = new ServiceCollection();
        services.AddSingleton(new HooshvareLocalizedShortcutPromptsBuilder(OptionsFactory.Create(new AbpLocalizationOptions())));
        var contributor = new HelpDeskTicketingHooshvareDataSeedContributor(services.BuildServiceProvider());
        var board = contributor.GetSnapshots().Single(snapshot => snapshot.Key == HelpDeskBoardHooshvareKeys.Key);
        board.Definition.RuntimeOptions.UseMcpTools.ShouldBeTrue();
        board.Definition.RuntimeOptions.AllowedMcpToolNames.ShouldBe(new List<string>
        {
            HelpDeskBoardHooshvareKeys.Tools.Summarize,
            HelpDeskBoardHooshvareKeys.Tools.FindStuck,
            HelpDeskBoardHooshvareKeys.Tools.SuggestRebalance
        });
        board.Definition.ShortcutCapabilities.Values.ShouldAllBe(capability => capability == HooshvareShortcutCapability.Mcp);
        PlatformHooshvareKeys.GetLocalizationResourceNameOrNull(HelpDeskBoardHooshvareKeys.Key)
            .ShouldBe(PlatformHooshvareKeys.LocalizationResources.Ticketing);
    }

    private static TicketBoardAiAppService Service(ITicketBoardAiSnapshotSource source, bool enabled)
    {
        var app = new TicketBoardAiAppService(source);
        var features = Substitute.For<IFeatureChecker>();
        features.IsEnabledAsync(HelpDeskFeatures.Names.TicketingAiSuggestions).Returns(enabled);
        var clock = Substitute.For<IClock>();
        clock.Now.Returns(new DateTime(2026, 6, 10, 12, 0, 0, DateTimeKind.Utc));
        var services = new ServiceCollection();
        services.AddSingleton<IFeatureChecker>(features);
        services.AddSingleton<IClock>(clock);
        app.LazyServiceProvider = new AbpLazyServiceProvider(services.BuildServiceProvider());
        return app;
    }

    private static TicketBoardAiCard Card(string number, DateTime openedAt, DateTime? dueAt, Guid? assigneeId = null) => new()
    {
        TicketId = Guid.NewGuid(),
        Number = number,
        Subject = number,
        StatusKey = "InProgress",
        OpenedAt = openedAt,
        DueAt = dueAt,
        AssigneeId = assigneeId
    };
}
