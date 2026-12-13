using Shouldly;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;
using SufiChain.SufiPlatform.SufiCom;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp;
using Volo.Abp.Features;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormChatIntakeModelTests
{
    [Fact]
    public void Condition_kinds_match_the_chatbot_branching_core()
    {
        ((int)FormBranchConditionKind.Always).ShouldBe((int)BotBranchConditionKind.Always);
        ((int)FormBranchConditionKind.OptionEquals).ShouldBe((int)BotBranchConditionKind.OptionEquals);
        ((int)FormBranchConditionKind.AnswerEquals).ShouldBe((int)BotBranchConditionKind.AnswerEquals);
        ((int)FormBranchConditionKind.AnswerContains).ShouldBe((int)BotBranchConditionKind.AnswerContains);
        ((int)FormBranchConditionKind.FieldEquals).ShouldBe((int)BotBranchConditionKind.FieldEquals);
        ((int)FormBranchConditionKind.CustomAnswer).ShouldBe((int)BotBranchConditionKind.CustomAnswer);
    }

    [Fact]
    public void A_form_with_no_rules_stays_linear_and_visible()
    {
        var definition = SampleDefinition();
        definition.Pages.ShouldBeEmpty();
        definition.Fields.Count.ShouldBe(2);
        definition.Fields.ShouldAllBe(field => field.BranchRules.Count == 0);
        definition.ValidateBranchGraph();

        var shown = FormBranchNavigator.IsShown(
            Array.Empty<IFormBranchRule>(),
            new FormBranchAnswer("topic", "billing", "billing", false));
        shown.ShouldBeTrue();
        FormBranchNavigator.Resolve(
            Array.Empty<IFormBranchRule>(),
            new FormBranchAnswer("topic", "billing", "billing", false)).ShouldBeNull();
    }

    [Fact]
    public void First_matching_show_skip_or_next_rule_wins()
    {
        var skip = new FormFieldBranchRule(Guid.Parse("00000000-0000-0000-0000-000000000002"), 1, FormBranchConditionKind.Always, FormBranchAction.Skip, null);
        var next = new FormFieldBranchRule(Guid.Parse("00000000-0000-0000-0000-000000000001"), 0, FormBranchConditionKind.OptionEquals, FormBranchAction.Next, "billing", conditionValue: "billing");
        var current = new FormBranchAnswer("topic", null, "billing", false);

        var decision = FormBranchNavigator.Resolve(new IFormBranchRule[] { skip, next }, current);
        decision.ShouldNotBeNull();
        decision!.Value.Action.ShouldBe(FormBranchAction.Next);
        decision.Value.TargetKey.ShouldBe("billing");
        FormBranchNavigator.IsShown(new IFormBranchRule[] { skip, next }, current).ShouldBeTrue();

        var other = new FormBranchAnswer("topic", null, "other", false);
        FormBranchNavigator.Resolve(new IFormBranchRule[] { next, skip }, other)!.Value.Action.ShouldBe(FormBranchAction.Skip);
        FormBranchNavigator.IsShown(new IFormBranchRule[] { next, skip }, other).ShouldBeFalse();
    }

    [Fact]
    public void Field_equals_reads_an_earlier_answer_and_a_null_next_ends_the_form()
    {
        var rule = new FormPageBranchRule(
            Guid.NewGuid(),
            0,
            FormBranchConditionKind.FieldEquals,
            FormBranchAction.Next,
            null,
            "topic",
            "billing");
        var decision = FormBranchNavigator.Resolve(
            new[] { rule },
            new FormBranchAnswer("confirm", null, null, false),
            new[] { new FormBranchAnswer("topic", null, "billing", false) });

        decision.ShouldNotBeNull();
        decision!.Value.Action.ShouldBe(FormBranchAction.Next);
        decision.Value.TargetKey.ShouldBeNull();
    }

    [Fact]
    public void Page_and_field_rules_reject_an_unknown_target()
    {
        var definition = SampleDefinition();
        var page = new FormPage(Guid.NewGuid(), "details", "Details");
        page.ReplaceBranchRules(
            new[]
            {
                new FormPageBranchRule(Guid.NewGuid(), 0, FormBranchConditionKind.Always, FormBranchAction.Next, "missing")
            },
            definition.TenantId);
        definition.AddPage(page);

        var error = Should.Throw<BusinessException>(() => definition.ValidateBranchGraph());
        error.Code.ShouldBe(SufiFormsErrorCodes.FormBranchRuleInvalid);
    }

    [Fact]
    public void A_submission_stores_the_chat_session_and_the_session_links_back()
    {
        var sessionId = Guid.NewGuid();
        var record = new FormRecord(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "intake", 1, "{}");
        record.ChatSessionId.ShouldBeNull();
        record.SetChatSessionId(sessionId);
        record.ChatSessionId.ShouldBe(sessionId);
        record.SetChatSessionId(Guid.Empty);
        record.ChatSessionId.ShouldBeNull();

        var session = new ChatSession(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Visitor",
            AccessMode.PublicAnonymous,
            ConversationKind.Direct,
            ChannelOrigin.Web);
        session.FormRecordId.ShouldBeNull();
        var recordId = Guid.NewGuid();
        session.SetFormRecordId(recordId);
        session.FormRecordId.ShouldBe(recordId);
    }

    [Fact]
    public void An_inbox_with_no_intake_settings_keeps_the_previous_defaults()
    {
        var inbox = new LiveChatInboxConfig(Guid.NewGuid(), Guid.NewGuid(), "Support", "support", true, false);
        inbox.IntakeFormDefinitionId.ShouldBeNull();
        inbox.LanguageStepEnabled.ShouldBeFalse();
        inbox.OfferedLanguages.ShouldBeEmpty();
        inbox.RequireContactBeforeChat.ShouldBeTrue();

        var formId = Guid.NewGuid();
        inbox.SetIntake(formId, true, new[] { "fa", "en", " FA " });
        inbox.IntakeFormDefinitionId.ShouldBe(formId);
        inbox.LanguageStepEnabled.ShouldBeTrue();
        inbox.OfferedLanguages.ShouldBe(new[] { "fa", "en" });
    }

    [Fact]
    public void Interactive_intake_is_a_feature_flag_that_defaults_off()
    {
        HelpDeskFeatures.Names.LiveChatInteractiveIntake.ShouldBe("SufiHelpDesk.LiveChat.InteractiveIntake");
        var context = new FeatureDefinitionContext();
        new HelpDeskFeatureDefinitionProvider().Define(context);
        var group = context.GetGroupOrNull(HelpDeskFeatures.GroupName);
        group.ShouldNotBeNull();
        var feature = group!.Features.Single(item => item.Name == HelpDeskFeatures.Names.LiveChatInteractiveIntake);
        feature.DefaultValue.ShouldBe("false");
    }

    private static FormDefinition SampleDefinition()
    {
        var definition = new FormDefinition(Guid.NewGuid(), Guid.NewGuid(), "intake", "Intake", "Intake");
        definition.AddField(new FormField(Guid.NewGuid(), "topic", FormFieldType.Select, "Topic"));
        definition.AddField(new FormField(Guid.NewGuid(), "billing", FormFieldType.Text, "Billing"));
        return definition;
    }
}
