namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// How an approval rule selects a tool call.
/// </summary>
public enum AgentToolApprovalMatchKind
{
    Effect = 0,
    ToolName = 1,
    Category = 2
}
