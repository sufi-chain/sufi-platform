using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Effective access is the more restrictive of the agent definition and the edition ceiling.
/// A null result means the agent inherits the caller's own permissions (no extra approval list).
/// </summary>
public static class AgentAccessPolicy
{
    public const string MetadataKey = "SufiAI.AgentAccessLevel";

    public const string CeilingFull = "Full";

    public static string? Effective(string? storedScope, string? editionCeiling)
    {
        var ceiling = NormalizeCeiling(editionCeiling);
        var stored = HooshvareAgentToolScopeValues.Resolve(storedScope);
        if (stored == null)
        {
            return ceiling == HooshvareAgentToolScopeValues.Full ? null : ceiling;
        }

        return MoreRestrictive(stored, ceiling);
    }

    public static AgentAccessLevel ToAccess(string level)
    {
        return level switch
        {
            HooshvareAgentToolScopeValues.ReadOnly => AgentAccessLevel.ReadOnly,
            HooshvareAgentToolScopeValues.Limited => AgentAccessLevel.Limited,
            _ => AgentAccessLevel.Full
        };
    }

    public static IReadOnlyList<string> Filter(string? effectiveLevel, IEnumerable<string> toolNames)
    {
        var names = toolNames.Where(name => !string.IsNullOrWhiteSpace(name)).ToList();
        if (string.IsNullOrEmpty(effectiveLevel) || effectiveLevel == HooshvareAgentToolScopeValues.Full)
        {
            return names;
        }

        var visible = AgentToolGate.Visible(ToAccess(effectiveLevel), names.Select(McpToolClassification.DescribeKnown));
        return visible.Select(tool => tool.Name).ToList();
    }

    public static string NormalizeCeiling(string? editionCeiling)
    {
        if (string.Equals(editionCeiling, HooshvareAgentToolScopeValues.ReadOnly, StringComparison.OrdinalIgnoreCase))
        {
            return HooshvareAgentToolScopeValues.ReadOnly;
        }

        if (string.Equals(editionCeiling, HooshvareAgentToolScopeValues.Limited, StringComparison.OrdinalIgnoreCase))
        {
            return HooshvareAgentToolScopeValues.Limited;
        }

        return HooshvareAgentToolScopeValues.Full;
    }

    private static string MoreRestrictive(string left, string right)
    {
        return Rank(left) <= Rank(right) ? left : right;
    }

    private static int Rank(string level)
    {
        return level switch
        {
            HooshvareAgentToolScopeValues.ReadOnly => 0,
            HooshvareAgentToolScopeValues.Limited => 1,
            _ => 2
        };
    }
}
