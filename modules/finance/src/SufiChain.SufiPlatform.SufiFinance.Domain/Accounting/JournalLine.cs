using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Accounting;

/// <summary>
/// A single debit or credit line. A line must contain exactly one side.
/// </summary>
public class JournalLine : Entity<Guid>
{
    private readonly List<DimensionAssignment> _dimensions = [];

    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal DebitAmount { get; private set; }
    public decimal CreditAmount { get; private set; }
    public decimal BaseDebitAmount { get; private set; }
    public decimal BaseCreditAmount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public string BaseCurrencyCode { get; private set; } = string.Empty;
    public decimal ExchangeRate { get; private set; }
    public string? Description { get; private set; }
    public IReadOnlyCollection<DimensionAssignment> Dimensions => _dimensions.AsReadOnly();

    protected JournalLine()
    {
    }

    internal JournalLine(
        Guid id,
        Guid journalEntryId,
        Guid accountId,
        decimal debitAmount,
        decimal creditAmount,
        decimal baseDebitAmount,
        decimal baseCreditAmount,
        string currencyCode,
        string baseCurrencyCode,
        IEnumerable<DimensionAssignment>? dimensions,
        string? description) : base(id)
    {
        JournalEntryId = journalEntryId;
        AccountId = accountId;
        DebitAmount = debitAmount;
        CreditAmount = creditAmount;
        BaseDebitAmount = baseDebitAmount;
        BaseCreditAmount = baseCreditAmount;
        CurrencyCode = NormalizeCurrency(currencyCode);
        BaseCurrencyCode = NormalizeCurrency(baseCurrencyCode);
        ExchangeRate = SnapshotRate(debitAmount, creditAmount, baseDebitAmount, baseCreditAmount);
        Description = Check.Length(
            description,
            nameof(description),
            SufiFinanceAccountingConsts.JournalLineDescriptionLength);

        ValidateAmounts(debitAmount, creditAmount, baseDebitAmount, baseCreditAmount);
        SetDimensions(dimensions);
    }

    private void SetDimensions(IEnumerable<DimensionAssignment>? dimensions)
    {
        if (dimensions is null)
        {
            return;
        }

        foreach (var dimension in dimensions)
        {
            if (dimension.DimensionId == Guid.Empty || dimension.ValueId == Guid.Empty)
            {
                throw new BusinessException(SufiFinanceErrorCodes.AccountingDimensionValueNotFound);
            }

            if (_dimensions.Any(item => item.DimensionId == dimension.DimensionId))
            {
                throw new BusinessException(SufiFinanceErrorCodes.AccountingCodeAlreadyExists)
                    .WithData("DimensionId", dimension.DimensionId);
            }

            _dimensions.Add(dimension);
        }
    }

    private static void ValidateAmounts(
        decimal debitAmount,
        decimal creditAmount,
        decimal baseDebitAmount,
        decimal baseCreditAmount)
    {
        if (debitAmount < 0m || creditAmount < 0m || baseDebitAmount < 0m || baseCreditAmount < 0m)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingJournalLineAmountMustBePositive);
        }

        var hasDebit = debitAmount > 0m || baseDebitAmount > 0m;
        var hasCredit = creditAmount > 0m || baseCreditAmount > 0m;
        if (hasDebit == hasCredit)
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingJournalLineRequiresOneSide);
        }

        if ((debitAmount == 0m) != (baseDebitAmount == 0m) ||
            (creditAmount == 0m) != (baseCreditAmount == 0m))
        {
            throw new BusinessException(SufiFinanceErrorCodes.AccountingJournalLineRequiresOneSide);
        }
    }

    private static decimal SnapshotRate(
        decimal debitAmount,
        decimal creditAmount,
        decimal baseDebitAmount,
        decimal baseCreditAmount)
    {
        if (debitAmount != 0)
        {
            return decimal.Round(baseDebitAmount / debitAmount, 8, MidpointRounding.AwayFromZero);
        }

        if (creditAmount != 0)
        {
            return decimal.Round(baseCreditAmount / creditAmount, 8, MidpointRounding.AwayFromZero);
        }

        return 1m;
    }

    private static string NormalizeCurrency(string value) =>
        Check.NotNullOrWhiteSpace(
            value,
            nameof(value),
            SufiFinanceConsts.CurrencyCodeLength).Trim().ToUpperInvariant();
}
