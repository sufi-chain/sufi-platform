namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Handoff guards from the agent directory. These are hop and count limits, not timeouts.
/// </summary>
public static class AgentHandoffLimits
{
    public const int MaxDepth = 2;

    public const int MaxDelegationsPerTurn = 4;
}
