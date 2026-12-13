namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// One declared handoff. <see cref="Reason"/> is the text the model reads.
/// </summary>
public sealed class AgentHandoffEdge
{
    public AgentHandoffEdge(string targetAgentKey, string reason)
    {
        TargetAgentKey = targetAgentKey;
        Reason = reason;
    }

    public string TargetAgentKey { get; }

    public string Reason { get; }
}
