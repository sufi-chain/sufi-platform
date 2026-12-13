using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;
using SufiChain.SufiPlatform.SufiAI.MCP.Abstractions;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public static class AgentTurnGovernance
{
    public static void Apply(HooshvareOrchestrationResult orchestration, string? storedScope, string? editionCeiling)
    {
        var effective = AgentAccessPolicy.Effective(storedScope, editionCeiling);
        orchestration.AgentAccessLevel = effective;
        orchestration.AgentToolScope = effective switch
        {
            HooshvareAgentToolScopeValues.ReadOnly => AgentToolScope.ReadOnly,
            HooshvareAgentToolScopeValues.Full => AgentToolScope.Full,
            _ => null
        };
        orchestration.AllowedMcpToolNames = AgentAccessPolicy.Filter(effective, orchestration.AllowedMcpToolNames).ToList();
    }

    public static Dictionary<string, object?>? MetadataFor(string? accessLevel, Guid? liveRunId = null)
    {
        if (string.IsNullOrEmpty(accessLevel) && liveRunId is null)
        {
            return null;
        }

        var metadata = new Dictionary<string, object?>();
        if (!string.IsNullOrEmpty(accessLevel))
        {
            metadata[AgentAccessPolicy.MetadataKey] = accessLevel;
        }

        if (liveRunId is Guid runId)
        {
            metadata[LiveAgentRunResume.RunIdMetadataKey] = runId.ToString("D");
        }

        return metadata;
    }
}
