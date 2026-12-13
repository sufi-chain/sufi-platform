using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiFinance.Payments;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class InvoiceLineItemDto : EntityDto<Guid>
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TaxRate { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? ProductCode { get; set; }
    public string? Unit { get; set; }
    public int SortOrder { get; set; }
    public string? OriginalCurrencyCode { get; set; }
    public decimal? OriginalUnitPrice { get; set; }
    public decimal? FxRate { get; set; }
}

public class InvoicePaymentAttemptDto : EntityDto<Guid>
{
    public InvoicePaymentMethod Method { get; set; }
    public Guid? PaymentRequestId { get; set; }
    public Guid? WalletEntryId { get; set; }
    public string? ProviderKey { get; set; }
    public bool Succeeded { get; set; }
    public string? FailureReason { get; set; }
    public DateTime OccurredAt { get; set; }
    public decimal? FxRate { get; set; }
    public string? OriginalCurrencyCode { get; set; }
    public decimal? OriginalAmount { get; set; }
    public decimal? SettledAmount { get; set; }
}

public class InvoiceDto : EntityDto<Guid>
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public Guid CustomerUserId { get; set; }
    /// <summary>User name or full name from one batched lookup on the admin list. Empty when identity is unavailable.</summary>
    public string? CustomerDisplayName { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string? ExternalReference { get; set; }
    public DateTime? DueDate { get; set; }
    public InvoiceStatus Status { get; set; }
    public decimal Subtotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public Guid? PaymentRequestId { get; set; }

    /// <summary>The payer can reopen the bank-transfer form for this invoice. No new payment.</summary>
    public bool CanContinueManualTransfer { get; set; }
    public Guid? WalletEntryId { get; set; }
    public DateTime? PaidAt { get; set; }
    // VAT frozen at issue (D10)
    public bool VatEnabledAtIssue { get; set; }
    public decimal VatPercentAtIssue { get; set; }
    public bool RefundDue { get; set; }
    public Guid? OrphanedPaymentRequestId { get; set; }
    public decimal? OrphanedPaymentAmount { get; set; }
    public List<InvoiceLineItemDto> LineItems { get; set; } = [];
    public List<InvoicePaymentAttemptDto> PaymentAttempts { get; set; } = [];
}

public class GetInvoicesInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public InvoiceStatus? Status { get; set; }
    public string? CurrencyCode { get; set; }
    public Guid? CustomerUserId { get; set; }
}

public class CreateInvoiceLineItemDto
{
    [Required, StringLength(SufiFinanceInvoicingConsts.DescriptionLength)]
    public string Description { get; set; } = string.Empty;
    [Range(typeof(decimal), "0.00000001", "999999999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal Quantity { get; set; } = 1;
    [Range(typeof(decimal), "0", "999999999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal UnitPrice { get; set; }
    [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true)]
    public decimal TaxRate { get; set; }
    [StringLength(SufiFinanceInvoicingConsts.ProductCodeLength)]
    public string? ProductCode { get; set; }
    [StringLength(SufiFinanceInvoicingConsts.UnitLength)]
    public string? Unit { get; set; }
    [StringLength(SufiFinanceInvoicingConsts.CurrencyCodeLength)]
    public string? OriginalCurrencyCode { get; set; }
    public decimal? OriginalUnitPrice { get; set; }
}

public class CreateInvoiceDto
{
    public Guid CustomerUserId { get; set; }
    [Required, StringLength(SufiFinanceInvoicingConsts.CurrencyCodeLength)]
    public string CurrencyCode { get; set; } = string.Empty;
    [Required, StringLength(SufiFinanceInvoicingConsts.DescriptionLength)]
    public string Description { get; set; } = string.Empty;
    [StringLength(SufiFinanceInvoicingConsts.NotesLength)]
    public string? Notes { get; set; }
    [StringLength(SufiFinanceInvoicingConsts.ExternalReferenceLength)]
    public string? ExternalReference { get; set; }
    public DateTime? DueDate { get; set; }
    [MinLength(1)]
    public List<CreateInvoiceLineItemDto> LineItems { get; set; } = [];
}

public class UpdateInvoiceDto : CreateInvoiceDto
{
}

public class CancelInvoiceDto
{
    [Required, StringLength(SufiFinanceInvoicingConsts.ReasonLength)]
    public string Reason { get; set; } = string.Empty;
}

public class InvoicePaymentOptionsDto
{
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public bool WalletAvailable { get; set; }
    public decimal WalletBalance { get; set; }
    public List<GatewayConfigDto> Gateways { get; set; } = [];
}

public class PayInvoiceWithGatewayDto
{
    public Guid GatewayConfigId { get; set; }
    [Required, StringLength(SufiFinanceInvoicingConsts.IdempotencyKeyLength)]
    public string IdempotencyKey { get; set; } = string.Empty;
    public string? PayerRedirectUri { get; set; }
}

public class PayInvoiceWithWalletDto
{
    [Required, StringLength(SufiFinanceInvoicingConsts.IdempotencyKeyLength)]
    public string IdempotencyKey { get; set; } = string.Empty;
}
