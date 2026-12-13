using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// Immutable-after-posting double-entry accounting document.
/// </summary>
public class JournalEntry : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<JournalLine> _lines = [];

    public Guid? TenantId { get; private set; }
    public Guid JournalId { get; private set; }
    public Guid FiscalPeriodId { get; private set; }
    public string EntryNumber { get; private set; } = string.Empty;
    public DateTime EntryDate { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public string BaseCurrencyCode { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public JournalEntryStatus Status { get; private set; }
    public DateTime? PostedAt { get; private set; }
    public Guid? ReversalOfEntryId { get; private set; }
    public AccountingSourceReference SourceReference { get; private set; } = null!;
    public IReadOnlyCollection<JournalLine> Lines => _lines.AsReadOnly();

    protected JournalEntry()
    {
    }

    public JournalEntry(
        Guid id,
        Guid? tenantId,
        Guid journalId,
        Guid fiscalPeriodId,
        string entryNumber,
        DateTime entryDate,
        string currencyCode,
        string baseCurrencyCode,
        AccountingSourceReference sourceReference,
        string? description = null,
        Guid? reversalOfEntryId = null) : base(id)
    {
        TenantId = tenantId;
        JournalId = journalId;
        FiscalPeriodId = fiscalPeriodId;
        EntryNumber = Check.NotNullOrWhiteSpace(
            entryNumber,
            nameof(entryNumber),
            SufiFinanceAccountingConsts.JournalEntryNumberLength);
        EntryDate = entryDate;
        CurrencyCode = NormalizeCurrency(currencyCode);
        BaseCurrencyCode = NormalizeCurrency(baseCurrencyCode);
        SourceReference = sourceReference ?? throw new ArgumentNullException(nameof(sourceReference));
        Description = Check.Length(
            description,
            nameof(description),
            SufiFinanceAccountingConsts.JournalLineDescriptionLength);
        ReversalOfEntryId = reversalOfEntryId;
        Status = JournalEntryStatus.Draft;
    }

    public JournalLine AddLine(
        Guid lineId,
        Guid accountId,
        decimal debitAmount,
        decimal creditAmount,
        decimal baseDebitAmount,
        decimal baseCreditAmount,
        IEnumerable<DimensionAssignment>? dimensions = null,
        string? description = null)
    {
        EnsureEditable();
        if (accountId == Guid.Empty)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingAccountNotFound);
        }

        var line = new JournalLine(
            lineId,
            Id,
            accountId,
            debitAmount,
            creditAmount,
            baseDebitAmount,
            baseCreditAmount,
            CurrencyCode,
            BaseCurrencyCode,
            dimensions,
            description);
        _lines.Add(line);
        return line;
    }

    public void Post(DateTime postedAt)
    {
        EnsureEditable();
        if (_lines.Count < 2)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingJournalEntryRequiresLines);
        }

        var debitTotal = _lines.Sum(item => item.DebitAmount);
        var creditTotal = _lines.Sum(item => item.CreditAmount);
        var baseDebitTotal = _lines.Sum(item => item.BaseDebitAmount);
        var baseCreditTotal = _lines.Sum(item => item.BaseCreditAmount);
        if (debitTotal != creditTotal || baseDebitTotal != baseCreditTotal)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingJournalEntryMustBalance)
                .WithData("DebitTotal", debitTotal)
                .WithData("CreditTotal", creditTotal)
                .WithData("BaseDebitTotal", baseDebitTotal)
                .WithData("BaseCreditTotal", baseCreditTotal);
        }

        Status = JournalEntryStatus.Posted;
        PostedAt = postedAt;
    }

    public void MarkReversed()
    {
        if (Status != JournalEntryStatus.Posted)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingJournalEntryNotEditable);
        }

        Status = JournalEntryStatus.Reversed;
    }

    private void EnsureEditable()
    {
        if (Status != JournalEntryStatus.Draft)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingJournalEntryNotEditable)
                .WithData("EntryId", Id);
        }
    }

    private static string NormalizeCurrency(string value) =>
        Check.NotNullOrWhiteSpace(
            value,
            nameof(value),
            SufiFinanceConsts.CurrencyCodeLength).Trim().ToUpperInvariant();
}
