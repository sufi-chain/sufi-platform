using Shouldly;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Records;
using Volo.Abp;
using Xunit;

namespace SufiChain.SufiPlatform.SufiForms;

public class FormChatIntakeWalkerTests
{
    [Fact]
    public void A_form_with_no_rules_asks_every_field_in_order_and_still_requires_them()
    {
        var definition = Definition();
        var first = FormChatIntakeWalker.Read(definition, Array.Empty<FormChatIntakeGiven>());
        first.IsComplete.ShouldBeFalse();
        first.Question!.FieldKey.ShouldBe("topic");

        var second = FormChatIntakeWalker.Read(definition, new[]
        {
            new FormChatIntakeGiven("topic", "billing", "billing", false)
        });
        second.Question!.FieldKey.ShouldBe("details");

        var done = FormChatIntakeWalker.Read(definition, new[]
        {
            new FormChatIntakeGiven("topic", "billing", "billing", false),
            new FormChatIntakeGiven("details", "late invoice", null, true)
        });
        done.IsComplete.ShouldBeTrue();

        var path = FormChatIntakeWalker.EvaluateSubmission(definition, new Dictionary<string, string?>
        {
            ["topic"] = "billing"
        });
        path.IsComplete.ShouldBeFalse();
        path.MissingRequiredField.ShouldBe("details");

        var validator = new FormRecordValuesValidator();
        var error = Should.Throw<BusinessException>(() => validator.Validate(definition, new Dictionary<string, object?>
        {
            ["topic"] = "billing"
        }));
        error.Code.ShouldBe(SufiFormsErrorCodes.FormRecordRequiredFieldMissing);

        validator.Validate(definition, new Dictionary<string, object?>
        {
            ["topic"] = "billing",
            ["details"] = "late invoice"
        });
    }

    [Fact]
    public void A_skip_rule_hides_a_later_required_field_and_a_null_next_ends_the_form()
    {
        var definition = Definition();
        var details = definition.FindField("details")!;
        details.ReplaceBranchRules(
            new[]
            {
                new FormFieldBranchRule(
                    Guid.Parse("00000000-0000-0000-0000-000000000010"),
                    0,
                    FormBranchConditionKind.FieldEquals,
                    FormBranchAction.Skip,
                    null,
                    "topic",
                    "other")
            },
            definition.TenantId);
        definition.FindField("topic")!.ReplaceBranchRules(
            new[]
            {
                new FormFieldBranchRule(
                    Guid.Parse("00000000-0000-0000-0000-000000000011"),
                    0,
                    FormBranchConditionKind.OptionEquals,
                    FormBranchAction.Next,
                    null,
                    conditionValue: "stop")
            },
            definition.TenantId);

        var skipped = FormChatIntakeWalker.Read(definition, new[]
        {
            new FormChatIntakeGiven("topic", null, "other", false)
        });
        skipped.IsComplete.ShouldBeTrue();

        var path = FormChatIntakeWalker.EvaluateSubmission(definition, new Dictionary<string, string?>
        {
            ["topic"] = "other"
        });
        path.MissingRequiredField.ShouldBeNull();
        path.IncludedFieldNames.ShouldContain("topic");
        path.IncludedFieldNames.ShouldNotContain("details");

        var validator = new FormRecordValuesValidator();
        validator.Validate(definition, new Dictionary<string, object?>
        {
            ["topic"] = "other"
        });

        var ended = FormChatIntakeWalker.Read(definition, new[]
        {
            new FormChatIntakeGiven("topic", null, "stop", false)
        });
        ended.IsComplete.ShouldBeTrue();
    }

    [Fact]
    public void An_unknown_option_is_rejected_and_choice_options_are_the_buttons()
    {
        var definition = Definition();
        definition.FindField("topic")!.SetOptionsJson("""{"options":[{"key":"billing","label":"Billing"},{"key":"other","label":"Other"}]}""");

        var error = Should.Throw<BusinessException>(() => FormChatIntakeWalker.Read(definition, new[]
        {
            new FormChatIntakeGiven("topic", null, "nope", false)
        }));
        error.Code.ShouldBe(SufiFormsErrorCodes.FormChatIntakeAnswerRejected);

        var question = FormChatIntakeWalker.Read(definition, Array.Empty<FormChatIntakeGiven>()).Question!;
        question.Options.Select(option => option.Key).ShouldBe(new[] { "billing", "other" });
        question.AllowCustomAnswer.ShouldBeFalse();
    }

    private static FormDefinition Definition()
    {
        var definition = new FormDefinition(Guid.NewGuid(), Guid.NewGuid(), "intake", "Intake", "Intake");
        definition.AddField(new FormField(Guid.NewGuid(), "topic", FormFieldType.Select, "Topic", isRequired: true));
        definition.AddField(new FormField(Guid.NewGuid(), "details", FormFieldType.Text, "Details", isRequired: true, displayOrder: 1));
        return definition;
    }
}
