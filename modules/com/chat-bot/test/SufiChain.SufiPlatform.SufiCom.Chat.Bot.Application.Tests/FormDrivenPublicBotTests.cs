using NSubstitute;
using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Bindings;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Features;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Runtime;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Integration;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Features;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class FormDrivenPublicBotTests
{
    [Fact]
    public async Task StartAsync_FormDriven_returns_steps_without_a_published_flow()
    {
        var formId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var reader = Substitute.For<IFormQuestionCatalogReader>();
        reader.FindPublishedAsync(formId).Returns(new QuestionScriptDto
        {
            Mode = QuestionRunMode.FormDriven,
            Steps =
            [
                new QuestionStepDto
                {
                    Key = "name",
                    Prompt = "Your name",
                    StepType = BotIntakeStepType.Text,
                    AllowCustomAnswer = true
                }
            ]
        });
        var harness = new Harness(reader);

        var turn = await harness.Orchestrator.StartAsync(new StartPublicBotInput
        {
            BindingKey = "help",
            Mode = QuestionRunMode.FormDriven,
            FormDefinitionId = formId,
            AnonymousVisitorId = "visitor"
        });

        turn.StepCount.ShouldBeGreaterThan(0);
        turn.Card.ShouldNotBeNull();
        turn.Card!.Prompt.ShouldBe("Your name");
        await harness.Flows.DidNotReceive().FindPublishedByBotAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_missing_form_throws_FormCatalogUnavailable()
    {
        var harness = new Harness(Substitute.For<IFormQuestionCatalogReader>());

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.StartAsync(new StartPublicBotInput
        {
            BindingKey = "help",
            Mode = QuestionRunMode.FormDriven,
            FormDefinitionId = Guid.NewGuid()
        }));

        error.Code.ShouldBe(ChatBotErrorCodes.FormCatalogUnavailable);
    }

    [Fact]
    public async Task StartAsync_without_form_mode_still_requires_a_published_flow()
    {
        var harness = new Harness(Substitute.For<IFormQuestionCatalogReader>());

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.StartAsync(new StartPublicBotInput
        {
            BindingKey = "help",
            Mode = QuestionRunMode.ScriptedFlow
        }));

        error.Code.ShouldBe(ChatBotErrorCodes.NoPublishedFlow);
    }

    [Fact]
    public void Public_pane_shows_the_catalog_error_instead_of_a_zero_step_counter()
    {
        var razor = File.ReadAllText(Find("BotConversationPane.razor"));
        var code = File.ReadAllText(Find("BotConversationPane.razor.cs"));
        razor.ShouldContain("_startError");
        razor.ShouldNotContain("?? 0");
        code.ShouldContain("FormDefinitionId");
        code.ShouldContain("ModeName");
        code.ShouldContain("ChatBot:FormCatalogUnavailable");
    }

    private static string Find(string fileName)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var matches = dir.GetFiles(fileName, SearchOption.AllDirectories);
            var hit = matches.FirstOrDefault(file => file.FullName.Contains("Chat.Bot.Blazor", StringComparison.Ordinal));
            if (hit != null)
            {
                return hit.FullName;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(fileName);
    }

    private sealed class Harness
    {
        public Harness(IFormQuestionCatalogReader reader)
        {
            var botId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var definition = new BotDefinition(botId, null, "Help", "help");
            definition.Enable();
            var definitions = Substitute.For<IBotDefinitionRepository>();
            definitions.GetAsync(botId, true, Arg.Any<CancellationToken>()).Returns(definition);

            var binding = new BotChannelBinding(Guid.NewGuid(), null, botId, BotChannelType.Chat, BotPresentation.StepFlow, "help");
            var channels = Substitute.For<IBotChannelResolver>();
            channels.FindEnabledBindingAsync("help").Returns(binding);

            Flows = Substitute.For<IBotIntakeFlowRepository>();
            Flows.InsertAsync(Arg.Any<BotIntakeFlow>(), true, Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<BotIntakeFlow>());

            var sessions = Substitute.For<IBotSessionStateRepository>();
            sessions.InsertAsync(Arg.Any<BotSessionState>(), true, Arg.Any<CancellationToken>())
                .Returns(call => call.Arg<BotSessionState>());

            var chat = Substitute.For<IChatIntegrationService>();
            chat.CreateSessionAsync(Arg.Any<CreateChatSessionInput>()).Returns(new ChatSessionDto
            {
                Id = Guid.NewGuid(),
                AccessMode = AccessMode.PublicAnonymous
            });

            var bridge = Substitute.For<IChatBotChannelBridge>();
            bridge.PostQuestionCardAsync(Arg.Any<PostQuestionCardInput>()).Returns(Guid.NewGuid());

            Orchestrator = new BotConversationOrchestrator(
                channels,
                definitions,
                Flows,
                sessions,
                chat,
                bridge,
                [reader],
                Substitute.For<IChatBotAiReplyService>());

            var features = Substitute.For<IFeatureChecker>();
            features.IsEnabledAsync(ChatBotFeatures.Enable).Returns(true);
            var currentUser = Substitute.For<ICurrentUser>();
            var guids = Substitute.For<IGuidGenerator>();
            guids.Create().Returns(_ => Guid.NewGuid());
            var clock = Substitute.For<IClock>();
            clock.Now.Returns(DateTime.UtcNow);
            var tenant = Substitute.For<ICurrentTenant>();
            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<IFeatureChecker>().Returns(features);
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(currentUser);
            lazy.LazyGetRequiredService<IGuidGenerator>().Returns(guids);
            lazy.LazyGetRequiredService<IClock>().Returns(clock);
            lazy.LazyGetRequiredService<ICurrentTenant>().Returns(tenant);
            Orchestrator.LazyServiceProvider = lazy;
        }

        public BotConversationOrchestrator Orchestrator { get; }

        public IBotIntakeFlowRepository Flows { get; }
    }
}
