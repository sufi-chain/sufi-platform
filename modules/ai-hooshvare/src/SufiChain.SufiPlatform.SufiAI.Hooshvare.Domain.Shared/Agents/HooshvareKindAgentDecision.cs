using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// #314: <see cref="HooshvareKind.Agent"/> stays in the enum. The Chat Agent is the product that uses it.
/// </summary>
public static class HooshvareKindAgentDecision
{
    public const string Fate = "Used by the Chat Agent.";

    public const HooshvareKind Kind = HooshvareKind.Agent;

    public const string AgentKey = ProductAgentKeys.Chat;
}
