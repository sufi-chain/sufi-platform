using System;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Validation.Localization;

namespace SufiChain.SufiPlatform.Validation;

/// <summary>
/// Email check used by admin user DTOs. A plus-alias such as name+tag@gmail.com is valid
/// (QA V299). Blazor runs this attribute directly, so the failure text is localized here
/// when the validation context can resolve <see cref="SufiValidationResource"/>.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter, AllowMultiple = false)]
public sealed class SufiEmailAddressAttribute : ValidationAttribute
{
    public const string MessageKey = "The {0} field is not a valid e-mail address.";

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (IsAcceptable(value))
        {
            return ValidationResult.Success;
        }

        if (validationContext == null)
        {
            return new ValidationResult(MessageKey);
        }

        var memberName = validationContext.MemberName;
        var memberNames = memberName == null ? null : new[] { memberName };
        return new ValidationResult(Describe(validationContext), memberNames);
    }

    internal static bool IsAcceptable(object? value)
    {
        if (value == null)
        {
            return true;
        }

        if (value is not string text)
        {
            return false;
        }

        // Plus is a normal local-part character. Reject only a missing, duplicated, or
        // edge @, and a line break, which matches the framework email attribute.
        if (text.IndexOf('\r') >= 0 || text.IndexOf('\n') >= 0)
        {
            return false;
        }

        var at = text.IndexOf('@');
        return at > 0 && at < text.Length - 1 && at == text.LastIndexOf('@');
    }

    private static string Describe(ValidationContext validationContext)
    {
        var localizer = validationContext.GetService(typeof(IStringLocalizer<SufiValidationResource>)) as IStringLocalizer
            ?? validationContext.GetService(typeof(IStringLocalizer)) as IStringLocalizer;
        if (localizer == null)
        {
            return string.Format(CultureInfo.CurrentCulture, MessageKey, validationContext.DisplayName);
        }

        var displayName = ValidationMessageTemplates.LocalizeDisplayName(localizer, validationContext.DisplayName);
        return ValidationMessageTemplates.Format(localizer, new SufiEmailAddressAttribute(), displayName);
    }
}
