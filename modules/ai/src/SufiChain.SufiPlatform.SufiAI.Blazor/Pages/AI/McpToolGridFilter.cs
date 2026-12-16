using SufiChain.SufiPlatform.SufiAI.MCP.Tools;

namespace SufiChain.SufiPlatform.SufiAI.Blazor.Pages.AI;

/// <summary>
/// Client-side Type and Source filters so a single Enter (or any change) matches Internal and other values.
/// </summary>
public static class McpToolGridFilter
{
    public static IReadOnlyList<MCPToolDto> Apply(
        IEnumerable<MCPToolDto> tools,
        string? typeQuery,
        string? sourceQuery)
    {
        return tools.Where(tool =>
                Contains(tool.ToolType, typeQuery) &&
                Contains(tool.Source, sourceQuery))
            .ToList();
    }

    public static bool Contains(string? value, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        return (value ?? string.Empty).Contains(query.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
