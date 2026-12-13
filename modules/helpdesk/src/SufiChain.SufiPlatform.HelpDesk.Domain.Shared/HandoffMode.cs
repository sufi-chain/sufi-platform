namespace SufiChain.SufiPlatform.HelpDesk;

/// <summary>
/// LiveChat handoff profile state (not stored on ChatSession).
/// </summary>
public enum HandoffMode
{
    Waiting = 0,
    Operator = 1,
    Ai = 2
}
