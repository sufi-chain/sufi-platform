namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Priority;

/// <summary>
/// Condition a <c>PriorityRule</c> matches against.
/// </summary>
public enum PriorityRuleCondition
{
    /// <summary>Matches when the requester is flagged VIP.</summary>
    VipRequester = 0,

    /// <summary>Matches when the keyword occurs in subject/description (case-insensitive).</summary>
    Keyword = 1,

    /// <summary>Matches when the ticket category equals <c>PriorityRule.MatchValue</c>.</summary>
    Category = 2,

    /// <summary>Matches when the ticket channel equals <c>PriorityRule.MatchValue</c>.</summary>
    Channel = 3
}
