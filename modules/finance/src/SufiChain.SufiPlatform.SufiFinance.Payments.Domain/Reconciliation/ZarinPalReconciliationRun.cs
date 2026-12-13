using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public class ZarinPalReconciliationRun : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public const int ReportDayLength = 10;

    private readonly List<ZarinPalReconciliationItem> _items = [];

    public Guid? TenantId { get; private set; }
    public Guid GatewayConfigId { get; private set; }
    public string ReportDay { get; private set; } = string.Empty;
    public ZarinPalReconciliationStatus Status { get; private set; }
    public ZarinPalReportSource Source { get; private set; }
    public int MatchedCount { get; private set; }
    public int ZarinPalOnlyCount { get; private set; }
    public int OursOnlyCount { get; private set; }
    public int AmountMismatchCount { get; private set; }
    public string? FailureReason { get; private set; }
    public bool AlertSent { get; private set; }
    public IReadOnlyCollection<ZarinPalReconciliationItem> Items => _items.AsReadOnly();

    public bool HasDifference => ZarinPalOnlyCount + OursOnlyCount + AmountMismatchCount > 0;

    protected ZarinPalReconciliationRun()
    {
    }

    public ZarinPalReconciliationRun(Guid id, Guid? tenantId, Guid gatewayConfigId, string reportDay)
        : base(id)
    {
        TenantId = tenantId;
        GatewayConfigId = gatewayConfigId;
        ReportDay = CheckReportDay(reportDay);
        Status = ZarinPalReconciliationStatus.AwaitingUpload;
        Source = ZarinPalReportSource.Api;
    }

    public void Replace(
        ZarinPalReportSource source,
        ZarinPalReconciliationStatus status,
        string? failureReason,
        IEnumerable<ZarinPalReconciliationItem> items)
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

        MatchedCount = _items.Count(item => item.Bucket == ZarinPalReconciliationBucket.Matched);
        ZarinPalOnlyCount = _items.Count(item => item.Bucket == ZarinPalReconciliationBucket.ZarinPalOnly);
        OursOnlyCount = _items.Count(item => item.Bucket == ZarinPalReconciliationBucket.OursOnly);
        AmountMismatchCount = _items.Count(item => item.Bucket == ZarinPalReconciliationBucket.AmountMismatch);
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

public class ZarinPalReconciliationItem : Entity<Guid>
{
    public Guid RunId { get; private set; }
    public ZarinPalReconciliationBucket Bucket { get; private set; }
    public string? Authority { get; private set; }
    public string? ReferenceId { get; private set; }
    public long? AmountRials { get; private set; }
    public decimal? OurAmount { get; private set; }
    public string? CurrencyCode { get; private set; }
    public Guid? PaymentRequestId { get; private set; }
    public string? Note { get; private set; }

    protected ZarinPalReconciliationItem()
    {
    }

    public ZarinPalReconciliationItem(
        Guid id,
        ZarinPalReconciliationBucket bucket,
        string? authority,
        string? referenceId,
        long? amountRials,
        decimal? ourAmount,
        string? currencyCode,
        Guid? paymentRequestId,
        string? note) : base(id)
    {
        Bucket = bucket;
        Authority = Check.Length(authority, nameof(authority), SufiFinancePaymentsConsts.GatewayReferenceLength);
        ReferenceId = Check.Length(referenceId, nameof(referenceId), SufiFinancePaymentsConsts.ProviderReferenceLength);
        AmountRials = amountRials;
        OurAmount = ourAmount;
        CurrencyCode = currencyCode.IsNullOrWhiteSpace()
            ? null
            : Check.Length(currencyCode.Trim().ToUpperInvariant(), nameof(currencyCode), SufiFinancePaymentsConsts.CurrencyCodeLength);
        PaymentRequestId = paymentRequestId;
        Note = Check.Length(note, nameof(note), SufiFinancePaymentsConsts.FailureReasonLength);
    }

    internal void AttachTo(Guid runId) => RunId = runId;
}
