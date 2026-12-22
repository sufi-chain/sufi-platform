using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiPlatform.Validation.Localization;
using Volo.Abp.Localization;
using Xunit;

using CultureHelper = Volo.Abp.Localization.CultureHelper;

namespace SufiChain.SufiPlatform.Validation.Tests;

public class ValidationLocalizationTests : SufiValidationTestBase
{
    [Fact]
    public void Product_cultures_load_the_embedded_email_message()
    {
        foreach (var culture in new[] { "en", "fa", "ar", "es", "hu" })
        {
            using (CultureHelper.Use(CultureInfo.GetCultureInfo(culture)))
            {
                var localizer = GetRequiredService<IStringLocalizer<SufiValidationResource>>();
                var text = localizer[SufiEmailAddressAttribute.MessageKey].Value;
                text.ShouldNotBeNullOrWhiteSpace();
                if (culture != "en")
                {
                    text.ShouldNotBe(SufiEmailAddressAttribute.MessageKey);
                }
            }
        }
    }

    [Fact]
    public void Hungarian_credit_card_message_is_negative()
    {
        using (CultureHelper.Use(CultureInfo.GetCultureInfo("hu")))
        {
            var localizer = GetRequiredService<IStringLocalizer<SufiValidationResource>>();
            localizer["The {0} field is not a valid credit card number."].Value
                .ShouldContain("nem érvényes");
        }
    }

    [Fact]
    public void Spanish_length_messages_use_the_zero_placeholder()
    {
        using (CultureHelper.Use(CultureInfo.GetCultureInfo("es")))
        {
            var localizer = GetRequiredService<IStringLocalizer<SufiValidationResource>>();
            localizer["ThisFieldMustBeAStringOrArrayTypeWithAMaximumLengthOf{0}"].Value.ShouldContain("{0}");
            localizer["ThisFieldMustBeAStringOrArrayTypeWithAMaximumLengthOf{0}"].Value.ShouldNotContain("{1}");
        }
    }

    [Fact]
    public void Arabic_min_max_message_keeps_the_english_placeholder_order()
    {
        using (CultureHelper.Use(CultureInfo.GetCultureInfo("ar")))
        {
            var localizer = GetRequiredService<IStringLocalizer<SufiValidationResource>>();
            var text = localizer["The field {0} must be a string with a minimum length of {2} and a maximum length of {1}."].Value;
            text.ShouldContain("{2}");
            text.IndexOf("{2}", StringComparison.Ordinal).ShouldBeLessThan(text.IndexOf("{1}", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Plus_alias_email_is_accepted()
    {
        var attribute = new SufiEmailAddressAttribute();
        var context = new ValidationContext(new object());
        attribute.GetValidationResult("name+tag@gmail.com", context).ShouldBe(ValidationResult.Success);
        attribute.GetValidationResult("not-an-email", context).ShouldNotBe(ValidationResult.Success);
    }
}
