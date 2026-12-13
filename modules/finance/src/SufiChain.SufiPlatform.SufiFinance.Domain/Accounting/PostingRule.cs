using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Tenant-owned mapping from a financial source type to journal account targets.
/// The rule is configuration; it does not own the source transaction.
/// </summary>
public class PostingRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<PostingRuleLine> _lines = [];

    public Guid? TenantId { get; private set; }
    public string RuleKey { get; private set; } = string.Empty;
    public string SourceType { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid JournalId { get; private set; }
    public bool IsActive { get; private set; }
    public IReadOnlyCollection<PostingRuleLine> Lines => _lines.AsReadOnly();

    protected PostingRule()
    {
    }

    public PostingRule(
        Guid id,
        Guid? tenantId,
        string ruleKey,
        string sourceType,
        string name,
        Guid journalId,
        IEnumerable<PostingRuleLine> lines) : base(id)
    {
        TenantId = tenantId;
        RuleKey = Check.NotNullOrWhiteSpace(
            ruleKey,
            nameof(ruleKey),
            SufiFinanceAccountingConsts.PostingRuleKeyLength).Trim().ToUpperInvariant();
        SourceType = Check.NotNullOrWhiteSpace(
            sourceType,
            nameof(sourceType),
            SufiFinanceAccountingConsts.SourceTypeLength).Trim();
        Name = Check.NotNullOrWhiteSpace(
            name,
            nameof(name),
            SufiFinanceAccountingConsts.PostingRuleNameLength).Trim();
        JournalId = journalId == Guid.Empty
            ? throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleInvalid)
            : journalId;
        SetLines(lines);
        IsActive = true;
    }

    public void ReplaceLines(IEnumerable<PostingRuleLine> lines)
    {
        if (!IsActive)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleNotFound)
                .WithData("RuleKey", RuleKey);
        }

        SetLines(lines);
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private void SetLines(IEnumerable<PostingRuleLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var materialized = lines.ToList();
        if (materialized.Count < 2 ||
            materialized.Any(line => line.AccountId == Guid.Empty || line.AmountMultiplier <= 0m) ||
            materialized.GroupBy(line => line.AccountId).Any(group => group.Count() > 1))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleInvalid);
        }

        if (!materialized.Any(line => line.Side == PostingRuleSide.Debit) ||
            !materialized.Any(line => line.Side == PostingRuleSide.Credit))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingPostingRuleInvalid);
        }

        _lines.Clear();
        _lines.AddRange(materialized);
    }
}
