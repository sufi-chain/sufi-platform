using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Decides whether a tool is shown and whether a call may run.
/// The live orchestrator stays unwired while <see cref="Features.SufiAiHooshvaresFeatures.Agents"/> is off.
/// </summary>
public static class AgentToolGate
{
    public static AgentAccessLevel AccessFor(HooshvareKind kind, AgentAccessLevel requested)
    {
        return kind == HooshvareKind.Assistant ? AgentAccessLevel.ReadOnly : requested;
    }

    public static IReadOnlyList<AgentToolModel> Visible(AgentAccessLevel level, IEnumerable<AgentToolModel> tools)
    {
        return tools.Where(tool => LevelAllows(level, tool.Effect)).ToList();
    }

    public static AgentToolDecision Evaluate(
        AgentAccessLevel level,
        AgentToolModel tool,
        AgentToolApprovalList rules,
        IReadOnlySet<string> callerPermissions,
        IReadOnlySet<string> distinctToolCallsThisTurn,
        int? maxDistinctToolCalls,
        bool approved = false)
    {
        if (!LevelAllows(level, tool.Effect))
        {
            return AgentToolDecision.Of(AgentToolDecisionKind.Rejected, AgentToolGovernanceMessages.LevelRejected);
        }

        if (tool.RequiresPermission
            && (string.IsNullOrWhiteSpace(tool.PermissionName)
                || !callerPermissions.Contains(tool.PermissionName)))
        {
            return AgentToolDecision.Of(AgentToolDecisionKind.PermissionDenied, AgentToolGovernanceMessages.PermissionDenied);
        }

        if (maxDistinctToolCalls is int budget
            && !distinctToolCallsThisTurn.Contains(tool.Name)
            && distinctToolCallsThisTurn.Count >= budget)
        {
            return AgentToolDecision.Of(AgentToolDecisionKind.BudgetExceeded, AgentToolGovernanceMessages.BudgetExceeded);
        }

        if (!approved && rules.Matches(tool))
        {
            return AgentToolDecision.Of(AgentToolDecisionKind.PausedForApproval, AgentToolGovernanceMessages.PausedForApproval);
        }

        return AgentToolDecision.Allowed();
    }

    public static bool TryExecute(AgentToolDecision decision, Func<bool> execute)
    {
        if (!decision.Execute || decision.Kind != AgentToolDecisionKind.Allowed)
        {
            return false;
        }

        return execute();
    }

    private static bool LevelAllows(AgentAccessLevel level, McpToolEffect effect)
    {
        return level switch
        {
            AgentAccessLevel.ReadOnly => effect == McpToolEffect.Read,
            AgentAccessLevel.Limited => effect is McpToolEffect.Read or McpToolEffect.Draft,
            AgentAccessLevel.Full => true,
            _ => false
        };
    }
}
