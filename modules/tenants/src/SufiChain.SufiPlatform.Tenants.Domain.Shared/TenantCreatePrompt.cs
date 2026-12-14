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
}
