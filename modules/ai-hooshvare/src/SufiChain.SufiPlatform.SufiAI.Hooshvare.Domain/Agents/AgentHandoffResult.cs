namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public sealed class AgentHandoffResult
{
    public bool Accepted { get; init; }

    public string? Reason { get; init; }

    public string? Refusal { get; init; }

    public static AgentHandoffResult Accept(string reason)
    {
        return new AgentHandoffResult { Accepted = true, Reason = reason };
    }

    public static AgentHandoffResult Refuse(string refusal)
    {
        return new AgentHandoffResult { Accepted = false, Refusal = refusal };
    }
}
