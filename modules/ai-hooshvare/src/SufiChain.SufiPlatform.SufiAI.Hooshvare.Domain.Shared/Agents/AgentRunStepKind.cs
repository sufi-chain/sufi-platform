namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// A checkpoint is written after each completed step of either kind.
/// </summary>
public enum AgentRunStepKind
{
    LlmCall = 0,
    ToolCall = 1
}
