using System;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

/// <summary>
/// Catalog list filters for a host Iran MCP job row. The tenant query applies
/// these before the host rows are appended, and the append path applies them again.
/// </summary>
public static class IranMcpCatalogScope
{
    public static bool Matches(HooshvareDefinition definition, GetHooshvareCatalogInput input)
    {
        if (input.IncludePublicOnly && !definition.IsPublic)
        {
            return false;
        }

        if (input.Kind.HasValue && definition.Kind != input.Kind.Value)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(input.Purpose)
            && !string.Equals(definition.Purpose, input.Purpose, StringComparison.Ordinal))
        {
            return false;
        }

        return true;
    }
}
