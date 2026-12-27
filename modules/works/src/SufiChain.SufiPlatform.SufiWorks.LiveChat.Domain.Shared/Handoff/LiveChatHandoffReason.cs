namespace SufiChain.SufiPlatform.SufiWorks.LiveChat.Handoff;

/// <summary>
/// Reason a LiveChat session handoff mode changed. Audited per transition.
/// </summary>
/// <remarks>
/// <see cref="HandoffMode"/> and <see cref="HelpDeskMessageSenderKind"/>
/// (which replaces the per-module "LiveChatSenderType") live in
/// <c>SufiChain.SufiPlatform.SufiWorks.Domain.Shared</c> as shared suite contracts.
/// </remarks>
public enum LiveChatHandoffReason
{
    NewSession = 0,
    OperatorClaimed = 1,
    OperatorTakeover = 2,
    GivenToAi = 3,
    AiLimitExceeded = 4,
    AiUnavailable = 5,
    OperatorLeft = 6,
    SessionClosed = 7,
    /// <summary>
    /// AI denied by the policy gate (Phase 8): anonymous restriction, edition feature off,
    /// or <c>RequireOperatorForAnonymousHandoff</c>. Distinct from quota/provider denials.
    /// </summary>
    AiDenied = 8,

    /// <summary>
    /// The visitor asked for a person, by a typed phrase or the talk-to-a-person control.
    /// Distinct from an operator taking over and from an AI failure.
    /// </summary>
    VisitorRequested = 9,

    /// <summary>An operator passed the session to another operator.</summary>
    OperatorTransferred = 10
}
