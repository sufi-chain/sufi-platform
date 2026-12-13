namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// One tool as the gate sees it. <see cref="DescriptionIsTrusted"/> stays false.
/// </summary>
public sealed class AgentToolModel
{
    public string Name { get; init; } = string.Empty;

    public McpToolEffect Effect { get; init; }

    public string? Category { get; init; }

    public bool IsPublishClass { get; init; }

    public bool RequiresPermission { get; init; }

    public string? PermissionName { get; init; }

    public bool DescriptionIsTrusted { get; init; }
}
