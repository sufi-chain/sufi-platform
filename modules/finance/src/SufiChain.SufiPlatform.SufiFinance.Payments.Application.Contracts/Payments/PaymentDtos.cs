using System.ComponentModel.DataAnnotations;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class CreatePaymentDto
{
    [Range(typeof(decimal), "0.00000001", "999999999999999999", ParseLimitsInInvariantCulture = true)]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(SufiFinancePaymentsConsts.CurrencyCodeLength)]
    public string CurrencyCode { get; set; } = string.Empty;

    public Guid GatewayConfigId { get; set; }

    [StringLength(SufiFinancePaymentsConsts.IdempotencyKeyLength)]
    public string? IdempotencyKey { get; set; }

    [StringLength(SufiFinancePaymentsConsts.LinkedEntityTypeLength)]
    public string? LinkedEntityType { get; set; }

    public Guid? LinkedEntityId { get; set; }

    [StringLength(SufiFinancePaymentsConsts.RedirectUriLength)]
    public string? PayerRedirectUri { get; set; }
}

public class PaymentTransportDto
{
    public string Type { get; set; } = string.Empty;
    public string? Url { get; set; }
    public Dictionary<string, string> HiddenFields { get; set; } = [];
}

public class PaymentAttemptDto : EntityDto<Guid>
{
    public PaymentAttemptType Type { get; set; }
    public bool Succeeded { get; set; }
    public string? ProviderCode { get; set; }
    public string? ProviderReference { get; set; }
    public DateTime OccurredAt { get; set; }
}

public class PaymentDto : EntityDto<Guid>
{
    public long TrackingNumber { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public Guid GatewayConfigId { get; set; }
    public string ProviderKey { get; set; } = string.Empty;
    public PaymentStatus Status { get; set; }
    public string? GatewayReference { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string? FailureReason { get; set; }
    public string? PublicOrigin { get; set; }
    public string? PayerRedirectUri { get; set; }
    public bool CanRefund { get; set; }

    /// <summary>Localization key shown when Refund is disabled. Null when the payment can be refunded.</summary>
    public string? RefundUnavailableReason { get; set; }
    public string? LinkedEntityType { get; set; }
    public Guid? LinkedEntityId { get; set; }
    public string? ManualTransferReference { get; set; }
    public string? ManualReceiptNote { get; set; }
    public PaymentTransportDto? Transport { get; set; }
    public List<PaymentAttemptDto> Attempts { get; set; } = [];
}

public class GetPaymentsInput : PagedAndSortedResultRequestDto
{
    public string? Filter { get; set; }
    public PaymentStatus? Status { get; set; }
    public string? ProviderKey { get; set; }
}

public class PaymentCallbackDto
{
    [Required]
    [StringLength(SufiFinancePaymentsConsts.CallbackTokenLength)]
    public string CallbackToken { get; set; } = string.Empty;

    public string? RequestHost { get; set; }

    public Dictionary<string, string> Values { get; set; } = [];
}

public class PaymentWebhookDto
{
    [Required]
    public string Body { get; set; } = string.Empty;

    public Dictionary<string, string> Headers { get; set; } = [];
}

public class DecideManualPaymentDto
{
    public bool Approve { get; set; }

    [StringLength(SufiFinancePaymentsConsts.FailureReasonLength)]
    public string? Reason { get; set; }
}

public class SubmitManualTransferDto
{
    [Required]
    [StringLength(SufiFinancePaymentsConsts.ManualTransferReferenceLength)]
    public string TransferReference { get; set; } = string.Empty;

    [StringLength(SufiFinancePaymentsConsts.ManualReceiptNoteLength)]
    public string? ReceiptNote { get; set; }
}

public class RefundPaymentDto
{
    [Required]
    [StringLength(SufiFinancePaymentsConsts.FailureReasonLength)]
    public string Reason { get; set; } = string.Empty;
}
