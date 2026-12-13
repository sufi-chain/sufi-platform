namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Result of one tool-gate check. A paused call is not executed.
/// </summary>
public enum AgentToolDecisionKind
{
    Allowed = 0,
    Rejected = 1,
    PausedForApproval = 2,
    PermissionDenied = 3,
    BudgetExceeded = 4
}
