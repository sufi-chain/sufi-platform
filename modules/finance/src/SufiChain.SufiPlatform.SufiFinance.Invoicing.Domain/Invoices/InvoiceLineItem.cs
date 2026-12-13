using Volo.Abp;
using Volo.Abp.Domain.Entities;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class InvoiceLineItem : Entity<Guid>
{
    public Guid InvoiceId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal TaxRate { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public string? ProductCode { get; private set; }
    public string? Unit { get; private set; }
    public int SortOrder { get; private set; }

    /// <summary>When set with <see cref="OriginalUnitPrice"/>, pay-time FX may reprice <see cref="UnitPrice"/>.</summary>
    public string? OriginalCurrencyCode { get; private set; }

    public decimal? OriginalUnitPrice { get; private set; }

    public decimal? FxRate { get; private set; }

    protected InvoiceLineItem() { }

    public InvoiceLineItem(
        Guid id,
        Guid invoiceId,
        string description,
        decimal quantity,
        decimal unitPrice,
        decimal taxRate,
        string? productCode,
        string? unit,
        int sortOrder,
        string? originalCurrencyCode = null,
        decimal? originalUnitPrice = null) : base(id)
    {
        InvoiceId = invoiceId;
        SetValues(description, quantity, unitPrice, taxRate, productCode, unit, sortOrder, originalCurrencyCode, originalUnitPrice);
    }

    public void SetValues(
        string description,
        decimal quantity,
        decimal unitPrice,
        decimal taxRate,
        string? productCode,
        string? unit,
        int sortOrder,
        string? originalCurrencyCode = null,
        decimal? originalUnitPrice = null)
    {
        if (quantity <= 0 || unitPrice < 0 || taxRate < 0)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvalidLineAmount);

        var hasOriginalCurrency = !string.IsNullOrWhiteSpace(originalCurrencyCode);
        if (hasOriginalCurrency != originalUnitPrice.HasValue)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvalidLineAmount);
        if (originalUnitPrice is < 0)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvalidLineAmount);

        Description = Check.NotNullOrWhiteSpace(description, nameof(description), SufiFinanceInvoicingConsts.DescriptionLength);
        Quantity = quantity;
        UnitPrice = unitPrice;
        TaxRate = taxRate;
        ProductCode = Check.Length(productCode, nameof(productCode), SufiFinanceInvoicingConsts.ProductCodeLength);
        Unit = Check.Length(unit, nameof(unit), SufiFinanceInvoicingConsts.UnitLength);
        SortOrder = sortOrder;
        OriginalCurrencyCode = hasOriginalCurrency
            ? originalCurrencyCode!.Trim().ToUpperInvariant()
            : null;
        OriginalUnitPrice = originalUnitPrice;
        FxRate = null;
        // TODO(#204): IRR rounding pending accountant
        Subtotal = decimal.Round(quantity * unitPrice, 8, MidpointRounding.AwayFromZero);
        ApplyTaxRate(taxRate);
    }

    public bool NeedsFx(string invoiceCurrencyCode)
    {
        if (string.IsNullOrWhiteSpace(OriginalCurrencyCode) || !OriginalUnitPrice.HasValue)
        {
            return false;
        }

        // UnitPrice 0 with an original amount is an informational/included line — do not
        // convert into a payable IRR amount at pay time.
        if (UnitPrice == 0m && FxRate is null)
        {
            return false;
        }

        return !string.Equals(
            OriginalCurrencyCode,
            invoiceCurrencyCode.Trim().ToUpperInvariant(),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Sets the payable unit price from the original amount times <paramref name="rate"/> and freezes that rate.
    /// IRR uses <see cref="IrrSettlement"/> (ceiling to a whole rial, sufi-chain#204 still open).
    /// Other currencies ceiling to a whole unit of the invoice currency.
    /// </summary>
    public void ApplyFx(decimal rate, string invoiceCurrencyCode)
    {
        if (!OriginalUnitPrice.HasValue || string.IsNullOrWhiteSpace(OriginalCurrencyCode))
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvalidLineAmount);
        if (rate <= 0)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.FxRateUnavailable);

        FxRate = rate;
        UnitPrice = IrrSettlement.Applies(invoiceCurrencyCode)
            ? IrrSettlement.RoundUnitPrice(OriginalUnitPrice.Value, rate)
            : decimal.Ceiling(OriginalUnitPrice.Value * rate);
        Subtotal = decimal.Round(Quantity * UnitPrice, 8, MidpointRounding.AwayFromZero);
        ApplyTaxRate(TaxRate);
    }

    public void ApplyTaxRate(decimal taxRate)
    {
        if (taxRate < 0)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvalidLineAmount);
        TaxRate = taxRate;
        // TODO(#204): IRR rounding pending accountant
        TaxAmount = decimal.Round(Subtotal * taxRate / 100m, 8, MidpointRounding.AwayFromZero);
        TotalAmount = Subtotal + TaxAmount;
    }
}
