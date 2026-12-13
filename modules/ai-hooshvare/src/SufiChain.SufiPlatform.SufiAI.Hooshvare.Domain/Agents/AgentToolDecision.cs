namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public sealed class AgentToolDecision
{
    public AgentToolDecisionKind Kind { get; init; }

    public string? Message { get; init; }

    public bool Execute { get; init; }

    public static AgentToolDecision Allowed()
    {
        return new AgentToolDecision { Kind = AgentToolDecisionKind.Allowed, Execute = true };
    }

    public static AgentToolDecision Of(AgentToolDecisionKind kind, string message)
    {
        return new AgentToolDecision { Kind = kind, Message = message, Execute = false };
    }
}
