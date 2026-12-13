using SufiChain.SufiPlatform.SufiFinance.Invoicing.ETOs;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing;

public class Invoice : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<InvoiceLineItem> _lineItems = [];
    private readonly List<InvoicePaymentAttempt> _paymentAttempts = [];
    public Guid? TenantId { get; private set; }
    public string InvoiceNumber { get; private set; } = string.Empty;
    public Guid CustomerUserId { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string? Notes { get; private set; }
    public string? ExternalReference { get; private set; }
    public DateTime? DueDate { get; private set; }
    public InvoiceStatus Status { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal TotalAmount { get; private set; }
    public Guid? PaymentRequestId { get; private set; }
    public Guid? WalletEntryId { get; private set; }
    public DateTime? PaidAt { get; private set; }
    public DateTime? TerminalAt { get; private set; }
    public string? TerminalReason { get; private set; }
    /// <summary>
    /// A captured payment arrived after the invoice was cancelled or expired, and the
    /// operator chose the refund-due disposition (#194). Wallet credit leaves this false.
    /// </summary>
    public bool RefundDue { get; private set; }
    public Guid? OrphanedPaymentRequestId { get; private set; }
    public decimal? OrphanedPaymentAmount { get; private set; }
    // VAT frozen at issue time (D10)
    public bool VatEnabledAtIssue { get; private set; }
    public decimal VatPercentAtIssue { get; private set; }
    public IReadOnlyCollection<InvoiceLineItem> LineItems => _lineItems.AsReadOnly();
    public IReadOnlyCollection<InvoicePaymentAttempt> PaymentAttempts => _paymentAttempts.AsReadOnly();

    protected Invoice() { }

    public Invoice(Guid id, Guid? tenantId, string invoiceNumber, Guid customerUserId, string currencyCode,
        string description, DateTime? dueDate, string? notes, string? externalReference) : base(id)
    {
        TenantId = tenantId;
        InvoiceNumber = Check.NotNullOrWhiteSpace(invoiceNumber, nameof(invoiceNumber), SufiFinanceInvoicingConsts.InvoiceNumberLength);
        CustomerUserId = customerUserId;
        CurrencyCode = Check.NotNullOrWhiteSpace(currencyCode, nameof(currencyCode), SufiFinanceInvoicingConsts.CurrencyCodeLength).Trim().ToUpperInvariant();
        Description = Check.NotNullOrWhiteSpace(description, nameof(description), SufiFinanceInvoicingConsts.DescriptionLength);
        DueDate = dueDate;
        Notes = Check.Length(notes, nameof(notes), SufiFinanceInvoicingConsts.NotesLength);
        ExternalReference = Check.Length(externalReference, nameof(externalReference), SufiFinanceInvoicingConsts.ExternalReferenceLength);
        Status = InvoiceStatus.Draft;
    }

    public void ReplaceLines(IEnumerable<InvoiceLineItem> lines, bool? vatEnabled = null, decimal? vatPercent = null)
    {
        EnsureEditable();
        _lineItems.Clear();
        _lineItems.AddRange(lines);
        ApplyVat(Status != InvoiceStatus.Draft ? VatEnabledAtIssue : vatEnabled ?? true,
            Status != InvoiceStatus.Draft ? VatPercentAtIssue : vatPercent ?? 10m);
    }

    public void UpdateDetails(Guid customerUserId, string currencyCode, string description, DateTime? dueDate,
        string? notes, string? externalReference)
    {
        EnsureEditable();
        CustomerUserId = customerUserId;
        CurrencyCode = Check.NotNullOrWhiteSpace(currencyCode, nameof(currencyCode), SufiFinanceInvoicingConsts.CurrencyCodeLength).Trim().ToUpperInvariant();
        Description = Check.NotNullOrWhiteSpace(description, nameof(description), SufiFinanceInvoicingConsts.DescriptionLength);
        DueDate = dueDate;
        Notes = Check.Length(notes, nameof(notes), SufiFinanceInvoicingConsts.NotesLength);
        ExternalReference = Check.Length(externalReference, nameof(externalReference), SufiFinanceInvoicingConsts.ExternalReferenceLength);
    }

    public void Issue(Guid eventId, DateTime occurredAt, bool? vatEnabled = null, decimal? vatPercent = null)
    {
        if (Status != InvoiceStatus.Draft) throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotEditable);
        if (_lineItems.Count == 0) throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceHasNoLines);

        VatEnabledAtIssue = vatEnabled ?? true;
        VatPercentAtIssue = vatPercent ?? 10m;
        ApplyVat(VatEnabledAtIssue, VatPercentAtIssue);
        Status = InvoiceStatus.Pending;
        AddDistributedEvent(new InvoiceCreatedEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, InvoiceId = Id, InvoiceNumber = InvoiceNumber,
            TotalAmount = TotalAmount, CurrencyCode = CurrencyCode, CustomerUserId = CustomerUserId,
            VatEnabledAtIssue = VatEnabledAtIssue, VatPercentAtIssue = VatPercentAtIssue
        });
    }

    /// <summary>
    /// Reprices FX lines while Pending only, then re-applies the VAT frozen at issue.
    /// Does not call <see cref="ReplaceLines"/>.
    /// </summary>
    public void RepriceFxLines(Func<string, string, decimal> resolveRate)
    {
        if (Status != InvoiceStatus.Pending)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotEditable);

        var changed = false;
        foreach (var item in _lineItems)
        {
            if (!item.NeedsFx(CurrencyCode))
            {
                continue;
            }

            item.ApplyFx(resolveRate(item.OriginalCurrencyCode!, CurrencyCode), CurrencyCode);
            changed = true;
        }

        if (changed)
        {
            ApplyVat(VatEnabledAtIssue, VatPercentAtIssue);
        }
    }

    public InvoicePaymentAttempt BeginGatewayPayment(Guid attemptId, Guid paymentRequestId, string providerKey,
        string idempotencyKey, DateTime occurredAt)
    {
        EnsurePayable();
        var existing = FindAttempt(idempotencyKey);
        if (existing != null)
        {
            if (existing.Method != InvoicePaymentMethod.Gateway || existing.PaymentRequestId != paymentRequestId)
                throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentAttemptConflict);
            return existing;
        }
        var attempt = new InvoicePaymentAttempt(attemptId, Id, InvoicePaymentMethod.Gateway, idempotencyKey,
            occurredAt, paymentRequestId: paymentRequestId, providerKey: providerKey);
        FreezeSettlement(attempt);
        _paymentAttempts.Add(attempt);
        PaymentRequestId = paymentRequestId;
        Status = InvoiceStatus.WaitingForPayment;
        return attempt;
    }

    public InvoicePaymentAttempt RecordWalletPayment(Guid attemptId, Guid walletEntryId, string idempotencyKey,
        DateTime occurredAt, Guid eventId)
    {
        EnsurePayable();
        var existing = FindAttempt(idempotencyKey);
        if (existing != null)
        {
            if (existing.Method != InvoicePaymentMethod.Wallet || existing.WalletEntryId != walletEntryId)
                throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentAttemptConflict);
            return existing;
        }
        var attempt = new InvoicePaymentAttempt(attemptId, Id, InvoicePaymentMethod.Wallet, idempotencyKey,
            occurredAt, walletEntryId: walletEntryId);
        FreezeSettlement(attempt);
        attempt.Complete(null, walletEntryId, null);
        _paymentAttempts.Add(attempt);
        WalletEntryId = walletEntryId;
        MarkPaid(null, InvoicePaymentMethod.Wallet, occurredAt, eventId);
        return attempt;
    }

    /// <summary>
    /// Records a captured payment that arrived after cancel or expiry. Does not mark the invoice paid.
    /// The same payment request is a no-op so a second delivery does not flip the flag.
    /// </summary>
    public void RecordOrphanedGatewayPayment(Guid paymentRequestId, decimal amount, string currencyCode, bool refundDue)
    {
        if (Status is not (InvoiceStatus.Cancelled or InvoiceStatus.Expired))
        {
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotPayable);
        }

        if (amount != TotalAmount ||
            !string.Equals(currencyCode, CurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
        }

        if (OrphanedPaymentRequestId == paymentRequestId)
        {
            return;
        }

        OrphanedPaymentRequestId = paymentRequestId;
        OrphanedPaymentAmount = amount;
        RefundDue = refundDue;
        _paymentAttempts.FirstOrDefault(item => item.PaymentRequestId == paymentRequestId)
            ?.Complete(paymentRequestId, null, null);
    }

    public void CompleteGatewayPayment(Guid paymentRequestId, decimal amount, string currencyCode,
        DateTime occurredAt, Guid eventId)
    {
        if (Status == InvoiceStatus.Paid) return;
        if (Status is InvoiceStatus.Cancelled or InvoiceStatus.Expired)
            return;
        if (PaymentRequestId != paymentRequestId || amount != TotalAmount ||
            !string.Equals(currencyCode, CurrencyCode, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.PaymentMismatch);
        _paymentAttempts.FirstOrDefault(item => item.PaymentRequestId == paymentRequestId)?.Complete(paymentRequestId, null, null);
        MarkPaid(paymentRequestId, InvoicePaymentMethod.Gateway, occurredAt, eventId);
    }

    public void FailGatewayPayment(Guid paymentRequestId, string? reason)
    {
        if (Status != InvoiceStatus.WaitingForPayment || PaymentRequestId != paymentRequestId) return;
        _paymentAttempts.FirstOrDefault(item => item.PaymentRequestId == paymentRequestId)?.Fail(reason);
        PaymentRequestId = null;
        Status = InvoiceStatus.Pending;
    }

    public void Cancel(string reason, DateTime occurredAt, Guid eventId)
    {
        if (Status == InvoiceStatus.Cancelled) return;
        if (Status is not (InvoiceStatus.Draft or InvoiceStatus.Pending or InvoiceStatus.WaitingForPayment))
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotPayable);
        Status = InvoiceStatus.Cancelled;
        TerminalAt = occurredAt;
        TerminalReason = Check.NotNullOrWhiteSpace(reason, nameof(reason), SufiFinanceInvoicingConsts.ReasonLength);
        AddDistributedEvent(new InvoiceCancelledEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, InvoiceId = Id, Reason = TerminalReason
        });
    }

    public void MarkPartiallyPaid(Guid? paymentRequestId, decimal paidAmount, DateTime occurredAt, Guid eventId)
    {
        EnsurePayable();
        Status = InvoiceStatus.PartiallyPaid;
        PaidAt = occurredAt;
        TerminalAt = occurredAt;
        AddDistributedEvent(new InvoicePaidEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, InvoiceId = Id,
            PaymentRequestId = paymentRequestId, PaidAmount = paidAmount, CurrencyCode = CurrencyCode,
            PaymentMethod = InvoicePaymentMethod.Wallet, ExternalReference = ExternalReference
        });
    }

    /// <summary>
    /// A draft can be removed. Issued invoices stay; cancel those instead.
    /// </summary>
    public void DeleteDraft()
    {
        if (Status != InvoiceStatus.Draft)
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotEditable);
    }

    public void Expire(DateTime occurredAt, Guid eventId)
    {
        if (Status == InvoiceStatus.Expired) return;
        EnsurePayable();
        if (!DueDate.HasValue || DueDate > occurredAt) throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotExpired);
        Status = InvoiceStatus.Expired;
        TerminalAt = occurredAt;
        AddDistributedEvent(new InvoiceExpiredEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, InvoiceId = Id
        });
    }

    private void MarkPaid(Guid? paymentRequestId, InvoicePaymentMethod method, DateTime occurredAt, Guid eventId)
    {
        Status = InvoiceStatus.Paid;
        PaidAt = occurredAt;
        TerminalAt = occurredAt;
        AddDistributedEvent(new InvoicePaidEto
        {
            Id = eventId, TenantId = TenantId, OccurredAt = occurredAt, InvoiceId = Id,
            PaymentRequestId = paymentRequestId, PaidAmount = TotalAmount, CurrencyCode = CurrencyCode,
            PaymentMethod = method, ExternalReference = ExternalReference
        });
    }

    private void ApplyVat(bool vatEnabled, decimal vatPercent)
    {
        var rate = vatEnabled ? vatPercent : 0m;
        foreach (var item in _lineItems)
            item.ApplyTaxRate(rate);
        Subtotal = _lineItems.Sum(item => item.Subtotal);
        TaxAmount = _lineItems.Sum(item => item.TaxAmount);
        TotalAmount = Subtotal + TaxAmount;
    }

    /// <summary>
    /// Copies the pay-time FX snapshot onto a new payment attempt. A later rate change does not rewrite it.
    /// </summary>
    private void FreezeSettlement(InvoicePaymentAttempt attempt)
    {
        var fxLines = _lineItems
            .Where(item => item.FxRate.HasValue && item.OriginalUnitPrice.HasValue && item.OriginalCurrencyCode != null)
            .ToList();
        if (fxLines.Count == 0)
        {
            return;
        }

        var currency = fxLines[0].OriginalCurrencyCode!;
        if (fxLines.Any(item => !string.Equals(item.OriginalCurrencyCode, currency, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var rates = fxLines.Select(item => item.FxRate!.Value).Distinct().ToList();
        var original = fxLines.Sum(item => item.Quantity * item.OriginalUnitPrice!.Value);
        attempt.FreezeSettlement(
            rates.Count == 1 ? rates[0] : null,
            currency,
            original,
            TotalAmount);
    }

    private InvoicePaymentAttempt? FindAttempt(string key) => _paymentAttempts.FirstOrDefault(item => item.IdempotencyKey == key);
    private void EnsureEditable()
    {
        if (Status is not (InvoiceStatus.Draft or InvoiceStatus.Pending))
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotEditable);
    }
    private void EnsurePayable()
    {
        if (Status is not (InvoiceStatus.Pending or InvoiceStatus.WaitingForPayment))
            throw new BusinessException(SufiFinanceInvoicingErrorCodes.InvoiceNotPayable);
    }
}
