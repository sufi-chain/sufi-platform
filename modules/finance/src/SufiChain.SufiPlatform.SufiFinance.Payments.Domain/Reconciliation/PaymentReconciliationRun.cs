using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class PaymentReconciliationRun : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const int ReportDayLength = 10;

    private readonly List<PaymentReconciliationItem> _items = [];

    public Guid? TenantId { get; private set; }
    public Guid GatewayConfigId { get; private set; }
    public string ReportDay { get; private set; } = string.Empty;
    public PaymentReconciliationStatus Status { get; private set; }
    public PaymentReportSource Source { get; private set; }
    public int MatchedCount { get; private set; }
    public int ProviderOnlyCount { get; private set; }
    public int OursOnlyCount { get; private set; }
    public int AmountMismatchCount { get; private set; }
    public string? FailureReason { get; private set; }
    public bool AlertSent { get; private set; }
    public IReadOnlyCollection<PaymentReconciliationItem> Items => _items.AsReadOnly();

    public bool HasDifference => ProviderOnlyCount + OursOnlyCount + AmountMismatchCount > 0;

    protected PaymentReconciliationRun()
    {
    }

    public PaymentReconciliationRun(Guid id, Guid? tenantId, Guid gatewayConfigId, string reportDay)
        : base(id)
    {
        TenantId = tenantId;
        GatewayConfigId = gatewayConfigId;
        ReportDay = CheckReportDay(reportDay);
        Status = PaymentReconciliationStatus.AwaitingUpload;
        Source = PaymentReportSource.Api;
    }

    public void Replace(
        PaymentReportSource source,
        PaymentReconciliationStatus status,
        string? failureReason,
        IEnumerable<PaymentReconciliationItem> items)
    {
        Source = source;
        Status = status;
        FailureReason = failureReason.IsNullOrWhiteSpace()
            ? null
            : Check.Length(failureReason.Trim(), nameof(failureReason), SufiFinancePaymentsConsts.FailureReasonLength);
        _items.Clear();
        foreach (var item in items)
        {
            item.AttachTo(Id);
            _items.Add(item);
        }

        MatchedCount = _items.Count(item => item.Bucket == PaymentReconciliationBucket.Matched);
        ProviderOnlyCount = _items.Count(item => item.Bucket == PaymentReconciliationBucket.ProviderOnly);
        OursOnlyCount = _items.Count(item => item.Bucket == PaymentReconciliationBucket.OursOnly);
        AmountMismatchCount = _items.Count(item => item.Bucket == PaymentReconciliationBucket.AmountMismatch);
        AlertSent = false;
    }

    public void MarkAlerted() => AlertSent = true;

    public static string CheckReportDay(string reportDay)
    {
        var value = Check.NotNullOrWhiteSpace(reportDay, nameof(reportDay), ReportDayLength);
        if (!DateTime.TryParseExact(
                value,
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out _))
        {
            throw new BusinessException(SufiFinancePaymentsErrorCodes.ReconciliationReportInvalid)
                .WithData("ReportDay", reportDay);
        }

        return value;
    }
}

public class PaymentReconciliationItem : Entity<Guid>
{
    public Guid RunId { get; private set; }
    public PaymentReconciliationBucket Bucket { get; private set; }
    public string? GatewayReference { get; private set; }
    public string? ReferenceId { get; private set; }
    public decimal? ProviderAmount { get; private set; }
    public decimal? OurAmount { get; private set; }
    public string? CurrencyCode { get; private set; }
    public Guid? PaymentRequestId { get; private set; }
    public string? Note { get; private set; }

    protected PaymentReconciliationItem()
    {
    }

    public PaymentReconciliationItem(
        Guid id,
        PaymentReconciliationBucket bucket,
        string? gatewayReference,
        string? referenceId,
        decimal? providerAmount,
        decimal? ourAmount,
        string? currencyCode,
        Guid? paymentRequestId,
        string? note) : base(id)
    {
        Bucket = bucket;
        GatewayReference = Check.Length(gatewayReference, nameof(gatewayReference), SufiFinancePaymentsConsts.GatewayReferenceLength);
        ReferenceId = Check.Length(referenceId, nameof(referenceId), SufiFinancePaymentsConsts.ProviderReferenceLength);
        ProviderAmount = providerAmount;
        OurAmount = ourAmount;
        CurrencyCode = currencyCode.IsNullOrWhiteSpace()
            ? null
            : Check.Length(currencyCode.Trim().ToUpperInvariant(), nameof(currencyCode), SufiFinancePaymentsConsts.CurrencyCodeLength);
        PaymentRequestId = paymentRequestId;
        Note = Check.Length(note, nameof(note), SufiFinancePaymentsConsts.FailureReasonLength);
    }

    internal void AttachTo(Guid runId) => RunId = runId;
}
