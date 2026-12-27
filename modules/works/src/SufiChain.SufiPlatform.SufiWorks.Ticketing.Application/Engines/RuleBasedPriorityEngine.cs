using SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Priority;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.PriorityRules;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Engines;

/// <summary>
/// MVP priority engine. Loads active <see cref="PriorityRule"/>s in order and applies
/// the first matching rule's <see cref="PriorityRule.ResultPriority"/>; falls back to
/// <see cref="TicketPriorityContext.FallbackPriority"/> when none match.
/// Replaces <c>NullPriorityEngine</c> via [Dependency(ReplaceServices = true)].
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IPriorityEngine))]
public class RuleBasedPriorityEngine : IPriorityEngine, ITransientDependency
{
    private readonly IPriorityRuleRepository _ruleRepository;

    public RuleBasedPriorityEngine(IPriorityRuleRepository ruleRepository)
    {
        _ruleRepository = ruleRepository;
    }

    public virtual async Task<TicketPriority> EvaluateAsync(TicketPriorityContext context, CancellationToken cancellationToken = default)
    {
        var rules = await _ruleRepository.GetActiveOrderedAsync(context.TenantId, cancellationToken);

        foreach (var rule in rules)
        {
            if (rule.ProjectId != null && rule.ProjectId != context.ProjectId)
            {
                continue;
            }

            if (Matches(rule, context))
            {
                return rule.ResultPriority;
            }
        }

        return context.FallbackPriority;
    }

    protected virtual bool Matches(PriorityRule rule, TicketPriorityContext context)
    {
        return rule.Condition switch
        {
            PriorityRuleCondition.VipRequester => context.RequesterIsVip,
            PriorityRuleCondition.Keyword => KeywordMatch(context.Subject, context.Description, rule.MatchValue),
            PriorityRuleCondition.Category => Guid.TryParse(rule.MatchValue, out var categoryId) && context.CategoryId == categoryId,
            PriorityRuleCondition.Channel => string.Equals(context.ChannelOrigin.ToString(), rule.MatchValue, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    protected virtual bool KeywordMatch(string subject, string description, string? keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return false;
        }

        var haystack = $"{subject} {description}";
        return haystack.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }
}
