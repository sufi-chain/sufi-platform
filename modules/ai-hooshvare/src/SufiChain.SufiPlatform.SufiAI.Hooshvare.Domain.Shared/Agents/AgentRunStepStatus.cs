namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// A completed step is skipped when the run resumes.
/// </summary>
public enum AgentRunStepStatus
{
    Pending = 0,
    Completed = 1,
    Failed = 2
}
