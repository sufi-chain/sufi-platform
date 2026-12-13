using System.ComponentModel.DataAnnotations;
using Shouldly;
using Xunit;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using SufiChain.SufiPlatform.SufiCom.Templates;

namespace SufiChain.SufiPlatform.SufiCom.Blazor.Tests;

public class NotificationEmailRulesTests
{
    [Fact]
    public void Blank_email_is_valid_for_in_app_only()
    {
        var input = Send(NotificationChannels.InApp, "");

        NotificationEmailRules.Validate(input, key => key).ShouldBeEmpty();
        ValidateRecipient(input.Recipients[0]).ShouldBeEmpty();
    }

    [Fact]
    public void Invalid_email_is_valid_until_the_email_channel_is_selected()
    {
        var input = Send(NotificationChannels.InApp | NotificationChannels.Sms, "not-an-email");

        NotificationEmailRules.Validate(input, key => key).ShouldBeEmpty();
    }

    [Fact]
    public void Email_channel_requires_an_address_and_rejects_a_malformed_one()
    {
        var blank = NotificationEmailRules.Validate(Send(NotificationChannels.Email, "  "), key => key).ToList();
        blank.ShouldContain(result => result.ErrorMessage == NotificationEmailRules.RequiredKey);

        var invalid = NotificationEmailRules.Validate(Send(NotificationChannels.Email, "not-an-email"), key => key).ToList();
        invalid.ShouldContain(result => result.ErrorMessage == NotificationEmailRules.InvalidKey);
        invalid.ShouldNotContain(result => result.ErrorMessage == NotificationEmailRules.RequiredKey);

        NotificationEmailRules.Validate(Send(NotificationChannels.Email, "person@example.com"), key => key).ShouldBeEmpty();
    }

    [Fact]
    public void Unknown_template_token_is_listed_and_a_parse_error_has_a_location()
    {
        var missing = TemplatePreviewDiagnostics.FindUnprovidedVariables("Hello {{ qa_missing }}", null);
        missing.ShouldBe(new[] { "qa_missing" });

        TemplatePreviewDiagnostics.FindUnprovidedVariables(
            "Hello {{ qa_missing }}",
            new Dictionary<string, object> { ["qa_missing"] = "ready" }).ShouldBeEmpty();

        var exception = Should.Throw<SufiChain.SufiPlatform.BusinessException>(() => TemplatePreviewDiagnostics.ThrowIfInvalid("{{ 1 + }}"));
        exception.Code.ShouldBe(SufiChain.SufiPlatform.SufiCom.SufiComDomainErrorCodes.TemplateParseFailed);
        exception.Data["Line"].ShouldBe(1);
        exception.Data["Column"].ShouldBe(8);
    }

    private static SendNotificationInput Send(NotificationChannels channels, string email)
    {
        return new SendNotificationInput
        {
            Channels = channels,
            Recipients = new List<NotificationRecipientInput> { new() { Email = email } }
        };
    }

    private static List<ValidationResult> ValidateRecipient(NotificationRecipientInput recipient)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(recipient, new ValidationContext(recipient), results, validateAllProperties: true);
        return results;
    }
}
