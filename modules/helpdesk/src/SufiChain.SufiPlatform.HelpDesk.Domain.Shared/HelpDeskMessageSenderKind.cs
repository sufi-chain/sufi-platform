namespace SufiChain.SufiPlatform.HelpDesk;

/// <summary>
/// HelpDesk sender classification mapped to Chat message metadata.
/// </summary>
public enum HelpDeskMessageSenderKind
{
    Visitor = 0,
    Operator = 1,
    Ai = 2,
    System = 3,
    InternalNote = 4
}
