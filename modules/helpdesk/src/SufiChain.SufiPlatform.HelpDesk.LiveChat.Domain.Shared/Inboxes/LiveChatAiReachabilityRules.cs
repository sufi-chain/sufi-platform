namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Inboxes;

public enum LiveChatAiReachability
{
    Off = 0,
    Ready = 1,
    Unreachable = 2
}

/// <summary>
/// Why an inbox with AI on still never answers a visitor. Does not change who answers.
/// </summary>
public static class LiveChatAiReachabilityRules
{
    public const string OperatorToAiHandoffDisabled = "OperatorToAiHandoffDisabled";
    public const string AnonymousAiRequiresOperator = "AnonymousAiRequiresOperator";
    public const string MissingWorkspace = "MissingWorkspace";

    public static (LiveChatAiReachability State, string? Reason) Evaluate(
        bool aiEnabled,
        LiveChatInitialHandoffMode initialHandoffMode,
        bool allowOperatorToAiHandoff,
        bool allowAnonymous,
        bool requireOperatorForAnonymous,
        bool bindingReady)
    {
        if (!aiEnabled)
        {
            return (LiveChatAiReachability.Off, null);
        }

        if (initialHandoffMode != LiveChatInitialHandoffMode.StartWithAi && !allowOperatorToAiHandoff)
        {
            return (LiveChatAiReachability.Unreachable, OperatorToAiHandoffDisabled);
        }

        if (allowAnonymous &&
            initialHandoffMode != LiveChatInitialHandoffMode.StartWithAi &&
            requireOperatorForAnonymous)
        {
            return (LiveChatAiReachability.Unreachable, AnonymousAiRequiresOperator);
        }

        if (!bindingReady)
        {
            return (LiveChatAiReachability.Unreachable, MissingWorkspace);
        }

        return (LiveChatAiReachability.Ready, null);
    }
}
