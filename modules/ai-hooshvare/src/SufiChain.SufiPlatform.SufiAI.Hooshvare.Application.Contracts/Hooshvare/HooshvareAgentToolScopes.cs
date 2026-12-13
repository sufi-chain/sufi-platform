namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// sufi-chain#384 slice 5: helpers for a Hooshvare's per-agent tool scope.
/// The value is stored as a canonical string (<see cref="HooshvareAgentToolScopeValues"/>) so the
/// multi-targeted contracts project does not depend on the net10.0-only <c>SufiAI.Domain</c> enum.
/// </summary>
public static class HooshvareAgentToolScopes
{
    /// <summary>
    /// sufi-chain#384 slice 5: UI/contract sentinel meaning "no stored scope" (inherit the user's own rights).
    /// The value is never persisted; the app service clears the stored property for it.
    /// </summary>
    public const string Inherit = HooshvareAgentToolScopeValues.Inherit;

    /// <summary>
    /// Resolves the stored scope string to the canonical value, or <c>null</c> when the agent inherits the
    /// user's own permissions. Unreadable values fail closed to <see cref="HooshvareAgentToolScopeValues.ReadOnly"/>.
    /// </summary>
    public static string? Resolve(string? value) => HooshvareAgentToolScopeValues.Resolve(value);
}
