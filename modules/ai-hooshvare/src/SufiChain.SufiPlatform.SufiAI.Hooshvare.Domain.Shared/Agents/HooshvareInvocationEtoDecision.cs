namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// #314: the unused invocation events are retired. Agent runs publish <c>AgentRunCompletedEto</c>.
/// Deleting the unused types is a sufi-platform change and is not done in this repository.
/// </summary>
public static class HooshvareInvocationEtoDecision
{
    public const string Fate = "Retired";

    public const string RequestedEventName = "SufiAI.Hooshvare.InvocationRequested";

    public const string ResponseEventName = "SufiAI.Hooshvare.ResponseReady";

    public const string Reason =
        "Neither event is published. Agent runs use AgentRunCompletedEto.";
}
