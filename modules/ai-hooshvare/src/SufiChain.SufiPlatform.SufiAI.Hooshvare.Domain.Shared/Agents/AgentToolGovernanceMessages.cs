namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Model-facing gate messages. The budget message is returned as a value, not thrown.
/// </summary>
public static class AgentToolGovernanceMessages
{
    public const string BudgetExceeded =
        "The distinct tool-call budget for this turn is used up, so this tool was not called.";

    public const string PermissionDenied =
        "The caller does not have the permission this tool requires, so the tool was not called.";

    public const string LevelRejected =
        "This access level does not allow that tool, so the tool was not called.";

    public const string PausedForApproval =
        "This tool matches the approval rule list. The call is paused until a reviewer decides.";

    public const string ApprovalRejected =
        "The reviewer rejected this tool call, so it was not executed.";
}
