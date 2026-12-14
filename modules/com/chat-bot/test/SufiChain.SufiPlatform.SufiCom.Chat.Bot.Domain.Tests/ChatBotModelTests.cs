using Shouldly;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Definitions;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Flows;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Sessions;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class ChatBotModelTests
{
    [Fact]
    public void Branch_rule_wins_over_the_linear_next_step()
    {
        var step = ChoiceStep();
        var next = BotFlowNavigator.ResolveNextStepKey(
            step,
            new BotAnswerSnapshot("topic", "billing", null, false));

        next.ShouldBe("billing");
    }

    [Fact]
    public void Option_link_is_used_when_no_rule_matches()
    {
        var step = ChoiceStep();
        var next = BotFlowNavigator.ResolveNextStepKey(
            step,
            new BotAnswerSnapshot("topic", "other", null, false));

        next.ShouldBe("other-path");
    }

    [Fact]
    public void Field_equals_reads_an_earlier_answer()
    {
        var step = new BotIntakeStep(Guid.NewGuid(), "confirm", BotIntakeStepType.Confirm, BotPresentation.Chat, "Confirm?", 2, true);
        step.AddBranchRule(new BotIntakeBranchRule(
            Guid.NewGuid(),
            0,
            BotBranchConditionKind.FieldEquals,
            "vip",
            "plan",
            "gold"));
        step.SetDefaultNextStepKey("standard");

        var next = BotFlowNavigator.ResolveNextStepKey(
            step,
            new BotAnswerSnapshot("confirm", "yes", "yes", false),
            new[] { new BotAnswerSnapshot("plan", "gold", "gold", false) });

        next.ShouldBe("vip");
    }

    [Fact]
    public void A_published_flow_rejects_step_edits()
    {
        var flow = ValidFlow();
        flow.Publish();

        var error = Should.Throw<Volo.Abp.BusinessException>(() => flow.AddStep(
            new BotIntakeStep(Guid.NewGuid(), "extra", BotIntakeStepType.Text, BotPresentation.Chat, "More", 9)));
        error.Code.ShouldBe(ChatBotErrorCodes.PublishedFlowImmutable);
    }

    [Fact]
    public void A_flow_that_was_published_stays_read_only_after_unpublish()
    {
        var flow = ValidFlow();
        var publishedAt = new DateTime(2026, 11, 8, 0, 0, 0, DateTimeKind.Utc);
        flow.Publish(publishedAt);
        flow.Unpublish();

        flow.IsPublished.ShouldBeFalse();
        flow.PublishedAt.ShouldBe(publishedAt);
        var error = Should.Throw<Volo.Abp.BusinessException>(() => flow.ReplaceSteps(new[]
        {
            new BotIntakeStep(Guid.NewGuid(), "replacement", BotIntakeStepType.Text, BotPresentation.Chat, "Changed", 0)
        }));
        error.Code.ShouldBe(ChatBotErrorCodes.PublishedFlowImmutable);
        flow.FindStep("topic").ShouldNotBeNull();
        flow.Steps.Count.ShouldBe(3);
    }

    [Fact]
    public void An_unknown_branch_target_is_rejected()
    {
        var flow = new BotIntakeFlow(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1);
        var step = new BotIntakeStep(Guid.NewGuid(), "only", BotIntakeStepType.Text, BotPresentation.Chat, "Name", 0);
        step.AddBranchRule(new BotIntakeBranchRule(Guid.NewGuid(), 0, BotBranchConditionKind.Always, "missing"));
        flow.AddStep(step);

        var error = Should.Throw<Volo.Abp.BusinessException>(() => flow.ValidateGraph());
        error.Code.ShouldBe(ChatBotErrorCodes.IntakeFlowInvalid);
    }

    [Fact]
    public void Session_records_the_path_and_waits_for_the_user()
    {
        var session = new BotSessionState(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, BotChannelType.Chat);
        var entered = new DateTime(2026, 11, 8, 0, 0, 0, DateTimeKind.Utc);
        session.EnterAwaiting(Guid.NewGuid(), "topic", entered);
        session.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);

        session.RecordAnswer(
            Guid.NewGuid(),
            "topic",
            null,
            "billing",
            false,
            Guid.NewGuid(),
            "billing",
            Guid.NewGuid(),
            true,
            entered.AddMinutes(1));

        session.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
        session.CurrentStepKey.ShouldBe("billing");
        session.Path.Count.ShouldBe(2);
        session.Path.OrderBy(step => step.Sequence).First().Outcome.ShouldBe(BotPathStepOutcome.Branched);
        session.Answers.Single().SelectedOptionValue.ShouldBe("billing");
        session.Answers.Single().QuestionMessageId.ShouldNotBeNull();
    }

    [Fact]
    public void The_last_answer_completes_the_session()
    {
        var session = new BotSessionState(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1, BotChannelType.Chat);
        session.EnterAwaiting(Guid.NewGuid(), "done", DateTime.UtcNow);
        session.RecordAnswer(Guid.NewGuid(), "done", "ok", null, true, null, null, null, false, DateTime.UtcNow);

        session.Status.ShouldBe(BotSessionStatus.Completed);
        session.CurrentStepKey.ShouldBeNull();
        session.Path.Single().Outcome.ShouldBe(BotPathStepOutcome.Advanced);
    }

    [Fact]
    public void Invalid_answers_are_rejected_before_they_are_stored()
    {
        var flow = ValidFlow();
        flow.Publish();
        var session = WaitingSession(flow, "topic");

        Should.Throw<Volo.Abp.BusinessException>(() => BotAnswerChecker.EnsureAcceptable(session, flow, "topic", "missing", null, false))
            .Code.ShouldBe(ChatBotErrorCodes.UnknownOption);
        Should.Throw<Volo.Abp.BusinessException>(() => BotAnswerChecker.EnsureAcceptable(session, flow, "billing", null, "acct", false))
            .Code.ShouldBe(ChatBotErrorCodes.UnexpectedStep);
        session.Answers.ShouldBeEmpty();
        session.CurrentStepKey.ShouldBe("topic");

        var locked = LockedChoiceFlow();
        locked.Publish();
        var lockedSession = WaitingSession(locked, "topic");
        Should.Throw<Volo.Abp.BusinessException>(() => BotAnswerChecker.EnsureAcceptable(lockedSession, locked, "topic", null, "something else", true))
            .Code.ShouldBe(ChatBotErrorCodes.CustomAnswerNotAllowed);
        Should.Throw<Volo.Abp.BusinessException>(() => BotAnswerChecker.EnsureAcceptable(lockedSession, locked, "topic", null, "something else", false))
            .Code.ShouldBe(ChatBotErrorCodes.CustomAnswerNotAllowed);
        lockedSession.Answers.ShouldBeEmpty();

        BotAnswerChecker.EnsureAcceptable(session, flow, "topic", "billing", null, false);
        session.RecordAnswer(Guid.NewGuid(), "topic", null, "billing", false, null, "billing", Guid.NewGuid(), true, DateTime.UtcNow);
        session.Answers.Count.ShouldBe(1);
        BotAnswerChecker.EnsureAcceptable(session, flow, "billing", null, "acct-1", false);
    }

    [Fact]
    public void Slug_is_normalized()
    {
        BotDefinition.NormalizeSlug("  Hello-Bot ").ShouldBe("hello-bot");
        Should.Throw<Volo.Abp.BusinessException>(() => BotDefinition.NormalizeSlug("has space"))
            .Code.ShouldBe(ChatBotErrorCodes.InvalidSlug);
    }

    [Fact]
    public void Question_card_keeps_the_quick_reply_and_rejects_a_custom_answer()
    {
        var card = new ChatQuestionCard(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Which plan?", false);
        card.AddReply(new ChatQuestionCardReply(Guid.NewGuid(), 0, "gold", "Gold"));
        card.AddReply(new ChatQuestionCardReply(Guid.NewGuid(), 1, "silver", "Silver"));

        card.RecordAnswer("gold", null, DateTime.UtcNow);
        card.SelectedReplyValue.ShouldBe("gold");
        card.AnswerText.ShouldBe("Gold");
        card.AnsweredAt.ShouldNotBeNull();

        var again = new ChatQuestionCard(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), "Which plan?", false);
        again.AddReply(new ChatQuestionCardReply(Guid.NewGuid(), 0, "gold", "Gold"));
        Should.Throw<Volo.Abp.BusinessException>(() => again.RecordAnswer(null, "something else", DateTime.UtcNow))
            .Code.ShouldBe(ChatErrorCodes.CustomAnswerNotAllowed);
    }

    [Fact]
    public void Question_card_message_type_is_distinct_from_the_payload()
    {
        var message = new ChatMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Which plan?", ChatMessageSenderKind.Assistant);
        message.MarkAsQuestionCard();
        message.GetMetadata()!.ContentKind.ShouldBe(ChatMessageContentKind.QuestionCard);
        message.GetMetadata()!.Location.ShouldBeNull();
    }

    private static BotSessionState WaitingSession(BotIntakeFlow flow, string stepKey)
    {
        var session = new BotSessionState(
            Guid.NewGuid(),
            flow.TenantId,
            Guid.NewGuid(),
            flow.BotDefinitionId,
            flow.Id,
            flow.Version,
            BotChannelType.Chat);
        session.EnterAwaiting(Guid.NewGuid(), stepKey, DateTime.UtcNow);
        return session;
    }

    private static BotIntakeFlow LockedChoiceFlow()
    {
        var flow = new BotIntakeFlow(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1);
        var step = new BotIntakeStep(
            Guid.NewGuid(),
            "topic",
            BotIntakeStepType.QuestionCard,
            BotPresentation.Chat,
            "What do you need?",
            0,
            allowCustomAnswer: false,
            defaultNextStepKey: "billing");
        step.AddOption(new BotIntakeStepOption(Guid.NewGuid(), 0, "billing", "Billing", "billing"));
        flow.AddStep(step);
        flow.AddStep(new BotIntakeStep(Guid.NewGuid(), "billing", BotIntakeStepType.Text, BotPresentation.Chat, "Account?", 1));
        return flow;
    }

    private static BotIntakeFlow ValidFlow()
    {
        var flow = new BotIntakeFlow(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1);
        flow.AddStep(ChoiceStep());
        flow.AddStep(new BotIntakeStep(Guid.NewGuid(), "billing", BotIntakeStepType.Text, BotPresentation.Chat, "Account?", 1));
        flow.AddStep(new BotIntakeStep(Guid.NewGuid(), "other-path", BotIntakeStepType.Content, BotPresentation.Both, "Thanks", 2));
        return flow;
    }

    private static BotIntakeStep ChoiceStep()
    {
        var step = new BotIntakeStep(
            Guid.NewGuid(),
            "topic",
            BotIntakeStepType.QuestionCard,
            BotPresentation.Chat,
            "What do you need?",
            0,
            allowCustomAnswer: true,
            defaultNextStepKey: "billing");
        step.AddOption(new BotIntakeStepOption(Guid.NewGuid(), 0, "billing", "Billing", "billing"));
        step.AddOption(new BotIntakeStepOption(Guid.NewGuid(), 1, "other", "Other", "other-path"));
        step.AddBranchRule(new BotIntakeBranchRule(
            Guid.NewGuid(),
            0,
            BotBranchConditionKind.OptionEquals,
            "billing",
            conditionValue: "billing"));
        return step;
    }
}
