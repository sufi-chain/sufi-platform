using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Validation;

namespace SufiChain.SufiPlatform.Settings;

/// <summary>
/// Bounds for the numeric identity and lockout settings on the security page.
/// Password length matches ABP Identity (6..128).
/// </summary>
public static class IdentitySettingsRules
{
    public static void Validate(IdentitySettingsDto input, Func<string, int, int, string>? rangeMessage = null)
    {
        var results = new List<ValidationResult>();
        RequireRange(results, input.PasswordRequiredLength, 6, 128, nameof(input.PasswordRequiredLength), rangeMessage);
        RequireRange(results, input.PasswordRequiredUniqueChars, 1, 128, nameof(input.PasswordRequiredUniqueChars), rangeMessage);
        RequireRange(results, input.PasswordMinimumAgeMinutes, 0, 525600, nameof(input.PasswordMinimumAgeMinutes), rangeMessage);
        RequireRange(results, input.LockoutMaxFailedAccessAttempts, 1, 100, nameof(input.LockoutMaxFailedAccessAttempts), rangeMessage);
        RequireRange(results, input.LockoutDefaultLockoutTimeSpanMinutes, 1, 1440, nameof(input.LockoutDefaultLockoutTimeSpanMinutes), rangeMessage);
        RequireRange(results, input.EmailConfirmationTokenLifespanHours, 1, 168, nameof(input.EmailConfirmationTokenLifespanHours), rangeMessage);
        RequireRange(results, input.PasswordResetTokenLifespanHours, 1, 168, nameof(input.PasswordResetTokenLifespanHours), rangeMessage);
        RequireRange(results, input.OtpTokenLifespanMinutes, 1, 60, nameof(input.OtpTokenLifespanMinutes), rangeMessage);
        RequireRange(results, input.OtpLength, 4, 10, nameof(input.OtpLength), rangeMessage);
        RequireRange(results, input.OtpMaxAttemptsPerCode, 1, 20, nameof(input.OtpMaxAttemptsPerCode), rangeMessage);
        RequireRange(results, input.OtpRateLimitPerIdentifierPerHour, 1, 100, nameof(input.OtpRateLimitPerIdentifierPerHour), rangeMessage);
        RequireRange(results, input.OtpResendCooldownSeconds, 0, 86400, nameof(input.OtpResendCooldownSeconds), rangeMessage);
        RequireRange(results, input.CaptchaChallengeExpirationMinutes, 1, 60, nameof(input.CaptchaChallengeExpirationMinutes), rangeMessage);
        if (results.Count > 0)
        {
            throw new AbpValidationException(results);
        }
    }

    public static void RequireExternalCaptchaKeys(
        IdentitySettingsDto input,
        string? storedTurnstileSecret,
        string? storedRecaptchaSecret,
        string turnstileSiteMessage,
        string turnstileSecretMessage,
        string recaptchaSiteMessage,
        string recaptchaSecretMessage)
    {
        var results = new List<ValidationResult>();
        if (IsProvider(input.CaptchaProvider, "Turnstile"))
        {
            RequireText(results, input.CaptchaTurnstileSiteKey, nameof(input.CaptchaTurnstileSiteKey), turnstileSiteMessage);
            if (string.IsNullOrWhiteSpace(input.CaptchaTurnstileSecretKey) && string.IsNullOrWhiteSpace(storedTurnstileSecret))
            {
                results.Add(new ValidationResult(turnstileSecretMessage, [nameof(input.CaptchaTurnstileSecretKey)]));
            }
        }

        if (IsProvider(input.CaptchaProvider, "Recaptcha"))
        {
            RequireText(results, input.CaptchaRecaptchaSiteKey, nameof(input.CaptchaRecaptchaSiteKey), recaptchaSiteMessage);
            if (string.IsNullOrWhiteSpace(input.CaptchaRecaptchaSecretKey) && string.IsNullOrWhiteSpace(storedRecaptchaSecret))
            {
                results.Add(new ValidationResult(recaptchaSecretMessage, [nameof(input.CaptchaRecaptchaSecretKey)]));
            }
        }

        if (results.Count > 0)
        {
            throw new AbpValidationException(results);
        }
    }

    private static void RequireRange(
        List<ValidationResult> results,
        int value,
        int min,
        int max,
        string member,
        Func<string, int, int, string>? rangeMessage)
    {
        if (value < min || value > max)
        {
            var message = rangeMessage?.Invoke(member, min, max) ?? $"{member} must be between {min} and {max}.";
            results.Add(new ValidationResult(message, new[] { member }));
        }
    }

    private static void RequireText(List<ValidationResult> results, string? value, string member, string message)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            results.Add(new ValidationResult(message, [member]));
        }
    }

    private static bool IsProvider(string? provider, string name) =>
        string.Equals(provider, name, StringComparison.OrdinalIgnoreCase);
}
