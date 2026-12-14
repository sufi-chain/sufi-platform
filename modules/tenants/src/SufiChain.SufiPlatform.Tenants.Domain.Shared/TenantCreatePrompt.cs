using System;

namespace SufiChain.SufiPlatform.Tenants;

/// <summary>
/// Create-tenant dialog rules shared by the Blazor modal and tests.
/// </summary>
public static class TenantCreatePrompt
{
    public static bool HasDraft(string? name, string? email, string? password) =>
        !string.IsNullOrWhiteSpace(name)
        || !string.IsNullOrWhiteSpace(email)
        || !string.IsNullOrWhiteSpace(password);

    /// <summary>
    /// Keeps the localized sentence and appends the business error code, matching the other coded errors.
    /// </summary>
    public static string WithErrorCode(string message, string? code)
    {
        if (string.IsNullOrWhiteSpace(code) || message.Contains(code, StringComparison.Ordinal))
        {
            return message;
        }

        return message + " (" + code + ")";
    }
}
