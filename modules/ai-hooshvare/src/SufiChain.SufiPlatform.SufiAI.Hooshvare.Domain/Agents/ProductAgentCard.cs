namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Agent-Card-shaped record. The shape can be exposed as an A2A Agent Card later.
/// </summary>
public sealed class ProductAgentCard
{
    public required string Key { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    public required IReadOnlyList<string> Skills { get; init; }

    public required IReadOnlyList<string> Tags { get; init; }

    public AgentAccessLevel AccessLevel { get; init; } = AgentAccessLevel.Full;

    public string Version { get; init; } = "1.0";

    public string? RequiredFeatureName { get; init; }

    public string? RequiredPermissionName { get; init; }

    public bool IsEnabled { get; init; } = true;

    public IReadOnlyList<AgentHooshvareBindingRule> Rules { get; init; } = Array.Empty<AgentHooshvareBindingRule>();

    public IReadOnlyList<string> ExplicitHooshvareKeys { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AgentHandoffEdge> Handoffs { get; init; } = Array.Empty<AgentHandoffEdge>();
}
