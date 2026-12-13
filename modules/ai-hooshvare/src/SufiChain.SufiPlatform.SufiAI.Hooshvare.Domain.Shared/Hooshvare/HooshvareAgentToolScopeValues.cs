using System;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// sufi-chain#384 slice 5: the stored values of a Hooshvare's per-agent tool scope.
/// Kept as plain strings here so the multi-targeted Hooshvare Domain/Contracts projects do not
/// depend on the net10.0-only <c>SufiAI.Domain</c> enum. The Application layer maps a canonical
/// value to <c>AgentToolScope</c> at the tool-call context.
/// </summary>
public static class HooshvareAgentToolScopeValues
{
    /// <summary>Property name used when the value is stored in ExtraProperties.</summary>
    public const string PropertyName = "AgentToolScope";

    /// <summary>Only tools explicitly marked read-only. Unmarked tools count as write (fail closed).</summary>
    public const string ReadOnly = "ReadOnly";

    /// <summary>Draft and pending-action tools only. Write tools, including publish, are refused.</summary>
    public const string Limited = "Limited";

    /// <summary>Every tool the bound user may run, except actions on the approval rule list.</summary>
    public const string Full = "Full";

    /// <summary>Sentinel meaning "no stored scope" (inherit the user's own permissions). Never persisted.</summary>
    public const string Inherit = "Inherit";

    /// <summary>
    /// Normalizes a stored or incoming value. Returns <c>null</c> for unset/empty/inherit,
    /// the canonical level (<see cref="ReadOnly"/>, <see cref="Limited"/>, or <see cref="Full"/>) for a valid value,
    /// and <c>false</c> from <paramref name="isValid"/> for anything unrecognized.
    /// </summary>
    public static string? Normalize(string? value, out bool isValid)
    {
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, Inherit, StringComparison.OrdinalIgnoreCase))
        {
            isValid = true;
            return null;
        }

        if (string.Equals(value, ReadOnly, StringComparison.OrdinalIgnoreCase))
        {
            isValid = true;
            return ReadOnly;
        }

        if (string.Equals(value, Limited, StringComparison.OrdinalIgnoreCase))
        {
            isValid = true;
            return Limited;
        }

        if (string.Equals(value, Full, StringComparison.OrdinalIgnoreCase))
        {
            isValid = true;
            return Full;
        }

        isValid = false;
        return null;
    }

    /// <summary>
    /// Resolves a stored/incoming value to the canonical level, or <c>null</c> when the agent inherits
    /// the user's own permissions. Unreadable values fail closed to <see cref="ReadOnly"/>.
    /// </summary>
    public static string? Resolve(string? value)
    {
        var normalized = Normalize(value, out var isValid);
        return isValid ? normalized : ReadOnly;
    }
}
