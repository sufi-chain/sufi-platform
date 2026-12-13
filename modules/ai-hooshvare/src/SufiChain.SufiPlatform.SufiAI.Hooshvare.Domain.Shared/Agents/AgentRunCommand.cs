namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Start, resume, and cancel are idempotent. A repeated command stays on the one legal state.
/// </summary>
public enum AgentRunCommand
{
    Start = 0,
    Resume = 1,
    Cancel = 2
}
