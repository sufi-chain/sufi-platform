using Microsoft.AspNetCore.Identity;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.ExceptionHandling;

namespace SufiChain.SufiPlatform.Account.Blazor;

/// <summary>
/// Maps ASP.NET Identity error codes to account form fields and password-change messages.
/// </summary>
public static class AccountIdentityErrorMap
{
    public const string PasswordMismatchCode = "PasswordMismatch";
    public const string CurrentPasswordIncorrectKey = "CurrentPasswordIncorrect";
    public const string UserNameField = "UserName";
    public const string EmailField = "Email";
    public const string PasswordField = "Password";
    public const string FormField = "Form";

    public static bool IsCurrentPasswordMismatch(Exception exception)
    {
        if (exception is AbpIdentityResultException identity)
        {
            return identity.IdentityResult.Errors.Any(error =>
                string.Equals(error.Code, PasswordMismatchCode, StringComparison.OrdinalIgnoreCase));
        }

        var code = exception is IHasErrorCode hasCode ? hasCode.Code : null;
        return !string.IsNullOrEmpty(code) &&
               code.Contains(PasswordMismatchCode, StringComparison.OrdinalIgnoreCase);
    }

    public static string FieldFor(string? identityErrorCode)
    {
        if (string.IsNullOrEmpty(identityErrorCode))
        {
            return FormField;
        }

        if (identityErrorCode.Contains("UserName", StringComparison.OrdinalIgnoreCase))
        {
            return UserNameField;
        }

        if (identityErrorCode.Contains("Email", StringComparison.OrdinalIgnoreCase))
        {
            return EmailField;
        }

        if (identityErrorCode.Contains("Password", StringComparison.OrdinalIgnoreCase))
        {
            return PasswordField;
        }

        return FormField;
    }

    public static IReadOnlyDictionary<string, string> FieldMessages(
        IEnumerable<IdentityError> errors,
        Func<IdentityError, string> localize)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var error in errors)
        {
            var field = FieldFor(error.Code);
            var message = localize(error);
            if (string.IsNullOrWhiteSpace(message))
            {
                continue;
            }

            if (map.TryGetValue(field, out var existing))
            {
                map[field] = existing + " " + message;
            }
            else
            {
                map[field] = message;
            }
        }

        return map;
    }
}
