using Shouldly;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Questions;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot;

public class QuestionEngineTests
{
    private static readonly DateTime Now = new(2026, 11, 18, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Scripted_mode_follows_a_branch_rule_and_resumes_on_the_next_step()
    {
        var script = new QuestionScript
        {
            Mode = QuestionRunMode.ScriptedFlow,
            Steps = new[]
            {
                Choice("topic", "billing", new[]
                {
                    new QuestionRule
                    {
                        Id = Guid.NewGuid(),
                        SortOrder = 0,
                        ConditionKind = BotBranchConditionKind.OptionEquals,
                        ConditionValue = "billing",
                        Action = QuestionRuleAction.Next,
                        TargetKey = "billing"
                    }
                }, "other"),
                Text("billing", "Account?"),
                Text("other", "What else?")
            }
        };

        var run = QuestionRun.Start(script, Now);
        run.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
        run.Current(script)!.Key.ShouldBe("topic");

        run.Answer(script, "topic", "billing", null, false, Now.AddMinutes(1));
        run.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
        run.CurrentStepKey.ShouldBe("billing");
        run.Path.First().Outcome.ShouldBe(BotPathStepOutcome.Branched);
        run.Answers.Single().SelectedOptionValue.ShouldBe("billing");
        run.Answers.Single().IsCustomAnswer.ShouldBeFalse();

        run.Answer(script, "billing", null, "acct-9", true, Now.AddMinutes(2));
        run.Status.ShouldBe(BotSessionStatus.Completed);
        run.Current(script).ShouldBeNull();
    }

    [Fact]
    public void Form_mode_skips_a_field_and_resumes_on_the_visible_one()
    {
        var script = new QuestionScript
        {
            Mode = QuestionRunMode.FormDriven,
            Steps = new[]
            {
                Choice("topic", null, Array.Empty<QuestionRule>(), "billing"),
                new QuestionStep
                {
                    Key = "billing",
                    Prompt = "Account?",
                    StepType = BotIntakeStepType.Text,
                    AllowCustomAnswer = true,
                    DefaultNextStepKey = "note",
                    Rules = new[]
                    {
                        new QuestionRule
                        {
                            Id = Guid.NewGuid(),
                            ConditionKind = BotBranchConditionKind.FieldEquals,
                            ConditionFieldKey = "topic",
                            ConditionValue = "other",
                            Action = QuestionRuleAction.Skip
                        }
                    }
                },
                Text("note", "Note")
            }
        };

        var run = QuestionRun.Start(script, Now);
        run.Answer(script, "topic", "other", null, false, Now.AddMinutes(1));

        run.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
        run.CurrentStepKey.ShouldBe("note");
        run.Answers.Single().SelectedOptionValue.ShouldBe("other");
    }

    [Fact]
    public void Agent_mode_walks_ad_hoc_questions_and_keeps_a_custom_answer()
    {
        var script = new QuestionScript
        {
            Mode = QuestionRunMode.AgentDriven,
            Steps = new[]
            {
                new QuestionStep
                {
                    Key = "q1",
                    Prompt = "Which plan?",
                    StepType = BotIntakeStepType.QuestionCard,
                    AllowCustomAnswer = true,
                    DefaultNextStepKey = "q2",
                    Options = new[]
                    {
                        new QuestionOption { Value = "gold", Label = "Gold" }
                    }
                },
                Text("q2", "Anything else?")
            }
        };

        var run = QuestionRun.Start(script, Now);
        run.Answer(script, "q1", null, "enterprise", true, Now.AddMinutes(1));
        run.CurrentStepKey.ShouldBe("q2");
        run.Answers.Single().IsCustomAnswer.ShouldBeTrue();
        run.Answers.Single().AnswerText.ShouldBe("enterprise");

        run.Answer(script, "q2", null, "no", true, Now.AddMinutes(2));
        run.Status.ShouldBe(BotSessionStatus.Completed);
    }

    [Fact]
    public void Invalid_answers_are_rejected_and_not_stored()
    {
        var script = new QuestionScript
        {
            Mode = QuestionRunMode.ScriptedFlow,
            Steps = new[] { Choice("topic", "billing", Array.Empty<QuestionRule>(), null) }
        };
        var run = QuestionRun.Start(script, Now);

        Should.Throw<Volo.Abp.BusinessException>(() => run.Answer(script, "topic", "missing", null, false, Now))
            .Code.ShouldBe(ChatBotErrorCodes.UnknownOption);
        Should.Throw<Volo.Abp.BusinessException>(() => run.Answer(script, "topic", null, "typed", true, Now))
            .Code.ShouldBe(ChatBotErrorCodes.CustomAnswerNotAllowed);
        Should.Throw<Volo.Abp.BusinessException>(() => run.Answer(script, "other", null, "x", true, Now))
            .Code.ShouldBe(ChatBotErrorCodes.UnexpectedStep);
        run.Answers.ShouldBeEmpty();
        run.Status.ShouldBe(BotSessionStatus.AwaitingUserInput);
    }

    [Fact]
    public void A_finished_run_does_not_accept_another_answer()
    {
        var script = new QuestionScript
        {
            Mode = QuestionRunMode.AgentDriven,
            Steps = new[] { Text("only", "Name") }
        };
        var run = QuestionRun.Start(script, Now);
        run.Answer(script, "only", null, "Ada", true, Now);
        run.Status.ShouldBe(BotSessionStatus.Completed);

        Should.Throw<Volo.Abp.BusinessException>(() => run.Answer(script, "only", null, "again", true, Now))
            .Code.ShouldBe(ChatBotErrorCodes.SessionNotWaiting);
    }

    [Fact]
    public void Quick_reply_and_custom_answer_are_both_stored_on_the_question_card()
    {
        var quick = Card();
        quick.RecordAnswer("gold", null, Now);
        quick.SelectedReplyValue.ShouldBe("gold");
        quick.AnswerText.ShouldBe("Gold");
        quick.AnsweredAt.ShouldNotBeNull();

        var custom = Card();
        custom.RecordAnswer(null, "enterprise", Now);
        custom.SelectedReplyValue.ShouldBeNull();
        custom.AnswerText.ShouldBe("enterprise");
        custom.AnsweredAt.ShouldNotBeNull();

        Should.Throw<Volo.Abp.BusinessException>(() => custom.RecordAnswer("gold", null, Now))
            .Code.ShouldBe(ChatErrorCodes.QuestionCardAlreadyAnswered);
    }

    private static QuestionStep Choice(string key, string? branchTarget, IReadOnlyList<QuestionRule> rules, string? defaultNext)
    {
        return new QuestionStep
        {
            Key = key,
            Prompt = key,
            StepType = BotIntakeStepType.SingleChoice,
            AllowCustomAnswer = false,
            DefaultNextStepKey = defaultNext,
            Options = new[]
            {
                new QuestionOption { Value = "billing", Label = "Billing", NextStepKey = branchTarget },
                new QuestionOption { Value = "other", Label = "Other" }
            },
            Rules = rules
        };
    }

    private static QuestionStep Text(string key, string prompt)
    {
        return new QuestionStep
        {
            Key = key,
            Prompt = prompt,
            StepType = BotIntakeStepType.Text,
            AllowCustomAnswer = true
        };
    }

    private static ChatQuestionCard Card()
    {
        var card = new ChatQuestionCard(Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(), "Which plan?", true);
        card.AddReply(new ChatQuestionCardReply(Guid.NewGuid(), 0, "gold", "Gold"));
        return card;
    }
}
