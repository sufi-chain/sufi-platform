using SufiChain.SufiPlatform.HelpDesk.LiveChat.Sessions;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Public;

/// <summary>
/// When the visitor widget shows «Thinking…». A system notice does not end it.
/// An assistant reply, an operator handoff, or a closed session does.
/// </summary>
public static class VisitorAiWait
{
    public static bool ShouldEnter(HandoffMode mode, bool inboxStartsWithAi, bool assistantReplyAfterVisitor)
    {
        if (assistantReplyAfterVisitor || mode == HandoffMode.Operator)
        {
            return false;
        }

        return mode == HandoffMode.Ai || (mode == HandoffMode.Waiting && inboxStartsWithAi);
    }
}
