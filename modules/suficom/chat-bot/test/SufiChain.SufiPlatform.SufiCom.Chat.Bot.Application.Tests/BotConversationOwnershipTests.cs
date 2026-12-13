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
using Volo.Abp.Users;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class BotConversationOwnershipTests
{
    [Fact]
    public async Task A_foreign_visitor_cannot_answer_another_session()
    {
        var session = WaitingSession("visitor-a");
        var harness = new Harness(session);

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.MessageAsync(new PublicBotMessageInput
        {
            BotSessionId = session.Id,
            StepKey = "topic",
            SelectedOptionValue = "billing",
            QuestionMessageId = Guid.NewGuid(),
            AnonymousVisitorId = "visitor-b"
        }));

        error.Code.ShouldBe(ChatBotErrorCodes.SessionNotOwned);
        session.Answers.ShouldBeEmpty();
        session.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
        await harness.Chat.DidNotReceive().RecordQuestionAnswerAsync(Arg.Any<RecordQuestionAnswerInput>());
    }

    [Fact]
    public async Task An_authenticated_user_cannot_answer_a_session_they_do_not_own()
    {
        var ownerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var otherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var session = WaitingSession("visitor-a", ownerId);
        var harness = new Harness(session);
        harness.CurrentUser.Id.Returns(otherId);
        harness.CurrentUser.IsAuthenticated.Returns(true);

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.MessageAsync(new PublicBotMessageInput
        {
            BotSessionId = session.Id,
            StepKey = "topic",
            SelectedOptionValue = "billing",
            AnonymousVisitorId = "visitor-a"
        }));

        error.Code.ShouldBe(ChatBotErrorCodes.SessionNotOwned);
        session.Answers.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_closed_session_rejects_another_answer()
    {
        var session = WaitingSession("visitor-a");
        session.Close();
        var harness = new Harness(session);

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.MessageAsync(Answer(session, "topic")));

        error.Code.ShouldBe(ChatBotErrorCodes.SessionNotWaiting);
        session.Answers.ShouldBeEmpty();
        session.Status.ShouldBe(BotSessionStatus.Closed);
        await harness.Chat.DidNotReceive().RecordQuestionAnswerAsync(Arg.Any<RecordQuestionAnswerInput>());
    }

    [Fact]
    public async Task A_finished_session_rejects_another_answer()
    {
        var session = WaitingSession("visitor-a");
        session.RecordAnswer(Guid.NewGuid(), "topic", "ok", null, true, null, null, null, false, DateTime.UtcNow);
        session.Status.ShouldBe(BotSessionStatus.Completed);
        var harness = new Harness(session);

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.MessageAsync(Answer(session, "topic")));

        error.Code.ShouldBe(ChatBotErrorCodes.SessionNotWaiting);
        session.Answers.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_stale_step_is_rejected()
    {
        var session = WaitingSession("visitor-a");
        var harness = new Harness(session);

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.MessageAsync(Answer(session, "billing")));

        error.Code.ShouldBe(ChatBotErrorCodes.UnexpectedStep);
        session.Answers.ShouldBeEmpty();
        session.CurrentStepKey.ShouldBe("topic");
        await harness.Chat.DidNotReceive().RecordQuestionAnswerAsync(Arg.Any<RecordQuestionAnswerInput>());
    }

    [Fact]
    public async Task Resume_rejects_a_foreign_visitor()
    {
        var session = WaitingSession("visitor-a");
        var harness = new Harness(session);

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.StartAsync(new StartPublicBotInput
        {
            BindingKey = "help",
            ChatSessionId = session.ChatSessionId,
            AnonymousVisitorId = "visitor-b"
        }));

        error.Code.ShouldBe(ChatBotErrorCodes.SessionNotOwned);
        await harness.ChatIntegration.DidNotReceive().CreateSessionAsync(Arg.Any<CreateChatSessionInput>());
    }

    [Fact]
    public async Task Resume_accepts_the_signed_in_owner_without_the_visitor_token()
    {
        var ownerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var session = WaitingSession("visitor-a", ownerId);
        var harness = new Harness(session);
        harness.CurrentUser.Id.Returns(ownerId);
        harness.CurrentUser.IsAuthenticated.Returns(true);

        var turn = await harness.Orchestrator.StartAsync(new StartPublicBotInput
        {
            BindingKey = "help",
            ChatSessionId = session.ChatSessionId,
            AnonymousVisitorId = "someone-else"
        });

        turn.BotSessionId.ShouldBe(session.Id);
        turn.AnonymousVisitorId.ShouldBe("visitor-a");
        turn.CurrentStepKey.ShouldBe("topic");
    }

    [Fact]
    public async Task The_bound_visitor_is_allowed_past_the_ownership_check()
    {
        var session = WaitingSession("visitor-a");
        var harness = new Harness(session, definitionEnabled: false);

        var error = await Should.ThrowAsync<Volo.Abp.BusinessException>(() => harness.Orchestrator.MessageAsync(Answer(session, "topic")));

        error.Code.ShouldBe(ChatBotErrorCodes.BotDisabled);
        session.Answers.ShouldBeEmpty();
    }

    private static PublicBotMessageInput Answer(BotSessionState session, string stepKey)
    {
        return new PublicBotMessageInput
        {
            BotSessionId = session.Id,
            StepKey = stepKey,
            AnswerText = "ok",
            IsCustomAnswer = true,
            QuestionMessageId = Guid.NewGuid(),
            AnonymousVisitorId = session.AnonymousVisitorId
        };
    }

    private static BotSessionState WaitingSession(string visitorId, Guid? ownerUserId = null)
    {
        var session = new BotSessionState(
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            Harness.BotId,
            Harness.FlowId,
            1,
            BotChannelType.Chat);
        session.BindOwner(visitorId, ownerUserId);
        session.EnterAwaiting(Guid.NewGuid(), "topic", DateTime.UtcNow);
        return session;
    }

    private sealed class Harness
    {
        public static readonly Guid BotId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        public static readonly Guid FlowId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        public Harness(BotSessionState session, bool definitionEnabled = true)
        {
            CurrentUser = Substitute.For<ICurrentUser>();
            CurrentUser.Id.Returns((Guid?)null);
            CurrentUser.IsAuthenticated.Returns(false);

            var features = Substitute.For<IFeatureChecker>();
            features.IsEnabledAsync(ChatBotFeatures.Enable).Returns(true);

            var sessions = Substitute.For<IBotSessionStateRepository>();
            sessions.GetAsync(session.Id, true, Arg.Any<CancellationToken>()).Returns(session);
            sessions.FindByChatSessionIdAsync(session.ChatSessionId, Arg.Any<CancellationToken>()).Returns(session);

            var definition = new BotDefinition(BotId, null, "Help", "help");
            if (definitionEnabled)
            {
                definition.Enable();
            }

            var definitions = Substitute.For<IBotDefinitionRepository>();
            definitions.GetAsync(BotId, true, Arg.Any<CancellationToken>()).Returns(definition);

            var binding = new BotChannelBinding(
                Guid.NewGuid(),
                null,
                BotId,
                BotChannelType.Chat,
                BotPresentation.Chat,
                "help");
            var channels = Substitute.For<IBotChannelResolver>();
            channels.FindEnabledBindingAsync("help").Returns(binding);

            var flow = new BotIntakeFlow(FlowId, null, BotId, 1);
            flow.AddStep(new BotIntakeStep(
                Guid.NewGuid(),
                "topic",
                BotIntakeStepType.Text,
                BotPresentation.Chat,
                "What is your name?",
                0));
            var flows = Substitute.For<IBotIntakeFlowRepository>();
            flows.GetAsync(FlowId, true, Arg.Any<CancellationToken>()).Returns(flow);

            Chat = Substitute.For<IChatBotChannelBridge>();
            ChatIntegration = Substitute.For<IChatIntegrationService>();

            Orchestrator = new BotConversationOrchestrator(
                channels,
                definitions,
                flows,
                sessions,
                ChatIntegration,
                Chat,
                Array.Empty<IFormQuestionCatalogReader>(),
                Substitute.For<IChatBotAiReplyService>());

            var lazy = Substitute.For<IAbpLazyServiceProvider>();
            lazy.LazyGetRequiredService<IFeatureChecker>().Returns(features);
            lazy.LazyGetRequiredService<ICurrentUser>().Returns(CurrentUser);
            Orchestrator.LazyServiceProvider = lazy;
        }

        public ICurrentUser CurrentUser { get; }

        public IChatBotChannelBridge Chat { get; }

        public IChatIntegrationService ChatIntegration { get; }

        public BotConversationOrchestrator Orchestrator { get; }
    }
}
