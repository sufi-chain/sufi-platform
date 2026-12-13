using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

public interface IJournalEntryRepository : IRepository<JournalEntry, Guid>
{
    Task<JournalEntry?> FindBySourceAsync(
        string sourceType,
        string sourceId,
        CancellationToken cancellationToken = default);
}

public interface IPostingRuleRepository : IRepository<PostingRule, Guid>
{
    Task<PostingRule?> FindByRuleKeyAsync(
        string ruleKey,
        CancellationToken cancellationToken = default);
}
