using SufiChain.SufiPlatform.SufiFinance.Payments.ETOs;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class PaymentRequest : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<PaymentAttempt> _attempts = [];

    public Guid? TenantId { get; private set; }
    public Guid? PayerUserId { get; private set; }
    public long TrackingNumber { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public Guid GatewayConfigId { get; private set; }
    public string ProviderKey { get; private set; } = string.Empty;
    public PaymentStatus Status { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public string? LinkedEntityType { get; private set; }
    public Guid? LinkedEntityId { get; private set; }
    public string? CallbackToken { get; private set; }
    public string? PublicOrigin { get; private set; }
    public string? GatewayReference { get; private set; }
    public string? ProviderReference { get; private set; }
    public string? CardHash { get; private set; }
    public string? MaskedCardPan { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public string? FailureReason { get; private set; }
    public string? PayerRedirectUri { get; private set; }
    public string? ManualTransferReference { get; private set; }
    public string? ManualReceiptNote { get; private set; }
    public IReadOnlyCollection<PaymentAttempt> Attempts => _attempts.AsReadOnly();

    protected PaymentRequest()
    {
    }

    public PaymentRequest(
        Guid id,
        Guid? tenantId,
        Guid? payerUserId,
        long trackingNumber,
        decimal amount,
        string currencyCode,
        Guid gatewayConfigId,
        string providerKey,
        string callbackToken,
        string publicOrigin,
        DateTime expiresAt,
        string? idempotencyKey = null,
        string? linkedEntityType = null,
        Guid? linkedEntityId = null,
        string? payerRedirectUri = null) : base(id)
    {
        if (trackingNumber <= 0)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidTrackingNumber);
        }

        if (amount <= 0)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidAmount);
        }

        TenantId = tenantId;
        PayerUserId = payerUserId;
        TrackingNumber = trackingNumber;
        Amount = amount;
        CurrencyCode = NormalizeCurrency(currencyCode);
        GatewayConfigId = gatewayConfigId;
        ProviderKey = Check.NotNullOrWhiteSpace(providerKey, nameof(providerKey), SufiFinancePaymentsConsts.ProviderKeyLength);
        CallbackToken = Check.NotNullOrWhiteSpace(callbackToken, nameof(callbackToken), SufiFinancePaymentsConsts.CallbackTokenLength);
        PublicOrigin = Check.NotNullOrWhiteSpace(publicOrigin, nameof(publicOrigin), SufiFinancePaymentsConsts.PublicOriginLength)
            .TrimEnd('/');
        IdempotencyKey = Check.Length(idempotencyKey, nameof(idempotencyKey), SufiFinancePaymentsConsts.IdempotencyKeyLength);
        LinkedEntityType = Check.Length(linkedEntityType, nameof(linkedEntityType), SufiFinancePaymentsConsts.LinkedEntityTypeLength);
        LinkedEntityId = linkedEntityId;
        PayerRedirectUri = NormalizeRelativeRedirectUri(payerRedirectUri);
        SetExpiry(expiresAt);
        Status = PaymentStatus.Created;
    }

    public static string? NormalizeRelativeRedirectUri(string? payerRedirectUri)
    {
        if (payerRedirectUri.IsNullOrWhiteSpace())
        {
            return null;
        }

        var trimmed = Check.Length(
            payerRedirectUri.Trim(),
            nameof(payerRedirectUri),
            SufiFinancePaymentsConsts.RedirectUriLength)!;
        if (!trimmed.StartsWith('/')
            || trimmed.StartsWith("//", StringComparison.Ordinal)
            || trimmed.Contains('\\')
            || trimmed.Contains("://", StringComparison.Ordinal))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidPayerRedirectUri);
        }

        return trimmed;
    }

    public void MarkRedirected(string gatewayReference)
    {
        EnsureStatus(PaymentStatus.Created);
        GatewayReference = Check.NotNullOrWhiteSpace(gatewayReference, nameof(gatewayReference), SufiFinancePaymentsConsts.GatewayReferenceLength);
        Status = PaymentStatus.Redirected;
    }

    public void MarkPendingManual(string gatewayReference)
    {
        EnsureStatus(PaymentStatus.Created);
        GatewayReference = Check.NotNullOrWhiteSpace(gatewayReference, nameof(gatewayReference), SufiFinancePaymentsConsts.GatewayReferenceLength);
        Status = PaymentStatus.PendingManual;
    }

    /// <summary>
    /// Records the payer's bank reference. A repeated submit replaces the reference
    /// until an admin decides. Terminal payments are left unchanged.
    /// </summary>
    public void RecordManualTransfer(string reference, string? receiptNote)
    {
        if (Status is PaymentStatus.Completed
            or PaymentStatus.Failed
            or PaymentStatus.Expired
            or PaymentStatus.Refunded
            or PaymentStatus.RefundRequested)
        {
            return;
        }

        EnsureStatus(PaymentStatus.PendingManual);
        ManualTransferReference = Check.NotNullOrWhiteSpace(
            reference.Trim(),
            nameof(reference),
            SufiFinancePaymentsConsts.ManualTransferReferenceLength);
        if (!receiptNote.IsNullOrWhiteSpace())
        {
            ManualReceiptNote = Check.Length(
                receiptNote.Trim(),
                nameof(receiptNote),
                SufiFinancePaymentsConsts.ManualReceiptNoteLength);
        }
    }

    public void BeginManualReview()
    {
        EnsureStatus(PaymentStatus.PendingManual);
        if (ManualTransferReference.IsNullOrWhiteSpace())
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.ManualTransferRequired);
        }

        Status = PaymentStatus.Verifying;
    }

    public void BeginVerification()
    {
        EnsureStatus(PaymentStatus.Redirected);
        Status = PaymentStatus.Verifying;
    }

    public void Complete(decimal verifiedAmount, string? gatewayReference, Guid eventId, DateTime occurredAt)
    {
        EnsureStatus(PaymentStatus.Verifying);
        if (verifiedAmount != Amount)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.VerifiedAmountMismatch)
                .WithData("ExpectedAmount", Amount)
                .WithData("VerifiedAmount", verifiedAmount);
        }

        if (GatewayReference.IsNullOrWhiteSpace())
        {
            GatewayReference = Check.Length(
                gatewayReference,
                nameof(gatewayReference),
                SufiFinancePaymentsConsts.GatewayReferenceLength);
        }
        Status = PaymentStatus.Completed;
        FailureReason = null;
        AddDistributedEvent(new PaymentCompletedEto
        {
            Id = eventId,
            TenantId = TenantId,
            OccurredAt = occurredAt,
            PaymentRequestId = Id,
            TrackingNumber = TrackingNumber,
            Amount = Amount,
            CurrencyCode = CurrencyCode,
            ProviderKey = ProviderKey,
            GatewayReference = GatewayReference,
            LinkedEntityType = LinkedEntityType,
            LinkedEntityId = LinkedEntityId,
            PayerUserId = PayerUserId
        });
    }

    public void RecordSettlementEvidence(string? providerReference, string? cardHash, string? maskedCardPan)
    {
        if (Status != PaymentStatus.Verifying)
        {
            ThrowInvalidTransition();
        }

        if (!providerReference.IsNullOrWhiteSpace())
        {
            ProviderReference = Check.Length(
                providerReference,
                nameof(providerReference),
                SufiFinancePaymentsConsts.ProviderReferenceLength);
        }

        if (!cardHash.IsNullOrWhiteSpace())
        {
            CardHash = Check.Length(cardHash, nameof(cardHash), SufiFinancePaymentsConsts.CardHashLength);
        }

        if (!maskedCardPan.IsNullOrWhiteSpace())
        {
            MaskedCardPan = Check.Length(
                maskedCardPan,
                nameof(maskedCardPan),
                SufiFinancePaymentsConsts.MaskedCardPanLength);
        }
    }

    public void Fail(string failureReason, Guid eventId, DateTime occurredAt)
    {
        if (Status is not (PaymentStatus.Created or PaymentStatus.Redirected or PaymentStatus.Verifying or PaymentStatus.PendingManual))
        {
            ThrowInvalidTransition();
        }

        FailureReason = Check.NotNullOrWhiteSpace(failureReason, nameof(failureReason), SufiFinancePaymentsConsts.FailureReasonLength);
        Status = PaymentStatus.Failed;
        AddFailureEvent(eventId, occurredAt, isExpired: false);
    }

    public void MarkExpired(Guid eventId, DateTime occurredAt)
    {
        EnsureStatus(PaymentStatus.Redirected);
        FailureReason = "PaymentExpired";
        Status = PaymentStatus.Expired;
        AddFailureEvent(eventId, occurredAt, isExpired: true);
    }

    public void RequestManualRefund(string reason, Guid eventId, DateTime occurredAt)
    {
        if (Status == PaymentStatus.RefundRequested)
        {
            return;
        }

        EnsureStatus(PaymentStatus.Completed);
        FailureReason = Check.NotNullOrWhiteSpace(reason, nameof(reason), SufiFinancePaymentsConsts.FailureReasonLength);
        Status = PaymentStatus.RefundRequested;
        AddDistributedEvent(new PaymentRefundRequestedEto
        {
            Id = eventId,
            TenantId = TenantId,
            OccurredAt = occurredAt,
            PaymentRequestId = Id,
            TrackingNumber = TrackingNumber,
            Amount = Amount,
            CurrencyCode = CurrencyCode,
            ProviderKey = ProviderKey,
            LinkedEntityType = LinkedEntityType,
            LinkedEntityId = LinkedEntityId,
            PayerUserId = PayerUserId,
            Reason = FailureReason
        });
    }

    public void MarkRefunded(decimal refundedAmount, string? providerRefundReference, Guid eventId, DateTime occurredAt)
    {
        EnsureStatus(PaymentStatus.Completed);
        if (refundedAmount != Amount)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.VerifiedAmountMismatch)
                .WithData("ExpectedAmount", Amount)
                .WithData("RefundedAmount", refundedAmount);
        }

        Status = PaymentStatus.Refunded;
        AddDistributedEvent(new PaymentRefundedEto
        {
            Id = eventId,
            TenantId = TenantId,
            OccurredAt = occurredAt,
            PaymentRequestId = Id,
            TrackingNumber = TrackingNumber,
            Amount = Amount,
            CurrencyCode = CurrencyCode,
            ProviderKey = ProviderKey,
            LinkedEntityType = LinkedEntityType,
            LinkedEntityId = LinkedEntityId,
            PayerUserId = PayerUserId,
            RefundedAmount = refundedAmount,
            ProviderRefundReference = Check.Length(providerRefundReference, nameof(providerRefundReference), SufiFinancePaymentsConsts.ProviderReferenceLength)
        });
    }

    public void AddAttempt(
        Guid attemptId,
        PaymentAttemptType type,
        bool succeeded,
        string requestSnapshot,
        string responseSnapshot,
        DateTime occurredAt,
        string? providerCode = null,
        string? providerReference = null)
    {
        _attempts.Add(new PaymentAttempt(
            attemptId,
            type,
            succeeded,
            requestSnapshot,
            responseSnapshot,
            occurredAt,
            providerCode,
            providerReference));
    }

    public bool HasProcessedWebhookEvent(string eventId)
    {
        return _attempts.Any(attempt =>
            attempt.Type == PaymentAttemptType.Webhook
            && string.Equals(attempt.ProviderCode, eventId, StringComparison.Ordinal));
    }

    private void SetExpiry(DateTime expiresAt)
    {
        if (expiresAt == default)
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidExpiry);
        }

        ExpiresAt = expiresAt;
    }

    private void EnsureStatus(PaymentStatus expected)
    {
        if (Status != expected)
        {
            ThrowInvalidTransition();
        }
    }

    private void ThrowInvalidTransition()
    {
        throw new BusinessException(SufiFinancePaymentsErrorCodes.InvalidStateTransition)
            .WithData("Status", Status);
    }

    private void AddFailureEvent(Guid eventId, DateTime occurredAt, bool isExpired)
    {
        AddDistributedEvent(new PaymentFailedEto
        {
            Id = eventId,
            TenantId = TenantId,
            OccurredAt = occurredAt,
            PaymentRequestId = Id,
            TrackingNumber = TrackingNumber,
            Amount = Amount,
            CurrencyCode = CurrencyCode,
            ProviderKey = ProviderKey,
            LinkedEntityType = LinkedEntityType,
            LinkedEntityId = LinkedEntityId,
            PayerUserId = PayerUserId,
            FailureReason = FailureReason!,
            IsExpired = isExpired
        });
    }

    private static string NormalizeCurrency(string currencyCode)
    {
        return Check.NotNullOrWhiteSpace(currencyCode, nameof(currencyCode), SufiFinancePaymentsConsts.CurrencyCodeLength)
            .Trim()
            .ToUpperInvariant();
    }
}
