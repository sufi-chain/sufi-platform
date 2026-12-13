namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Access enforced by the tool gate. Read-only drops write and draft tools.
/// Limited keeps draft tools and drops write tools. Full keeps every tool
/// that is not on the approval rule list.
/// </summary>
public enum AgentAccessLevel
{
    ReadOnly = 0,
    Limited = 1,
    Full = 2
}
