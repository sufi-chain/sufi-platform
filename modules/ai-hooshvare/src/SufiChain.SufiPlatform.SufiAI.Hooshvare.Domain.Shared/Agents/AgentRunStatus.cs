namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Legal states of one durable agent run.
/// </summary>
public enum AgentRunStatus
{
    Running = 0,
    Suspended = 1,
    Completed = 2,
    Failed = 3,
    DeadLetter = 4,
    Cancelled = 5
}
