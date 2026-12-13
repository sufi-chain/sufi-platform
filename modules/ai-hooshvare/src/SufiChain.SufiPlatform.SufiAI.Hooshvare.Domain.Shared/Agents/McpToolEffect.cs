namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// What an MCP tool does in the agent domain model.
/// Read-only tools are <see cref="Read"/>. CMS draft and proposal tools are <see cref="Draft"/>.
/// Every other tool is <see cref="Write"/>. The platform attribute stores the coarser
/// <c>AgentActionEffect</c> (Read or Write) beside this classification.
/// </summary>
public enum McpToolEffect
{
    Read = 0,
    Draft = 1,
    Write = 2
}
