using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public interface IAccountingPostingRuleLookup
{
    Task<bool> HasActiveRuleAsync(string ruleKey, CancellationToken cancellationToken = default);
}

public sealed class AccountingPostingRuleLookup : IAccountingPostingRuleLookup, ITransientDependency
{
    private readonly IPostingRuleRepository _postingRules;

    public AccountingPostingRuleLookup(IPostingRuleRepository postingRules)
    {
        _postingRules = postingRules;
    }

    public async Task<bool> HasActiveRuleAsync(string ruleKey, CancellationToken cancellationToken = default)
    {
        var rule = await _postingRules.FindByRuleKeyAsync(ruleKey, cancellationToken);
        return rule is { IsActive: true };
    }
}
