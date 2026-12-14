using System.ComponentModel.DataAnnotations;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

[IntegrationService]
public interface IInvoiceIntegrationService : IApplicationService
{
    Task<EnsureIssuedInvoiceResultDto> EnsureIssuedAsync(
        EnsureIssuedInvoiceDto input,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Read-only lookup by exact invoice ExternalReference in the current tenant.
    /// Returns null when no invoice exists for that reference under current-tenant isolation.
    /// </summary>
    Task<InvoiceByExternalReferenceDto?> GetByExternalReferenceAsync(
        string externalReference,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Read-only lookup by invoice id in the current tenant.
    /// Returns null when that id is missing under current-tenant isolation.
    /// </summary>
    Task<InvoiceByExternalReferenceDto?> GetByIdAsync(
        Guid invoiceId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Cancels an open invoice in the current tenant. Returns false when the id is missing
    /// or belongs to another tenant. Does not cancel a paid invoice.
    /// </summary>
    Task<bool> CancelAsync(
        Guid invoiceId,
        string reason,
        CancellationToken cancellationToken = default);
}

public class EnsureIssuedInvoiceDto
{
    public Guid CustomerUserId { get; set; }

    [Required, StringLength(SufiFinanceInvoicingConsts.CurrencyCodeLength)]
    public string CurrencyCode { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceInvoicingConsts.DescriptionLength)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(SufiFinanceInvoicingConsts.ExternalReferenceLength)]
    public string ExternalReference { get; set; } = string.Empty;

    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Workspace that owns the invoice. Used when the host issues an invoice for a tenant.
    /// A caller that already has a tenant cannot stamp a different tenant id.
    /// </summary>
    public Guid? TenantId { get; set; }

    [MinLength(1)]
    public List<CreateInvoiceLineItemDto> LineItems { get; set; } = [];
}

public class EnsureIssuedInvoiceResultDto
{
    public Guid InvoiceId { get; set; }
    public InvoiceStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    // VAT frozen at issue (D10)
    public bool VatEnabledAtIssue { get; set; }
    public decimal VatPercentAtIssue { get; set; }
}

/// <summary>
/// Read-only invoice snapshot for cross-module lookup by external reference (#582).
/// </summary>
public class InvoiceByExternalReferenceDto
{
    public Guid InvoiceId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string ExternalReference { get; set; } = string.Empty;
    public InvoiceStatus Status { get; set; }
    public decimal TotalAmount { get; set; }
    /// <summary>
    /// Amount recorded as paid. Equals <see cref="TotalAmount"/> when status is Paid; otherwise 0.
    /// </summary>
    public decimal PaidAmount { get; set; }
    public DateTime? PaidAt { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public Guid CustomerUserId { get; set; }
    public Guid? TenantId { get; set; }
    /// <summary>Gateway payment that settled the invoice, when one exists.</summary>
    public Guid? PaymentRequestId { get; set; }
}
