namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>
/// Daily payment reconciliation for every active gateway. Independent of ZarinPal recovery.
/// </summary>
public static class PaymentReconciliationSettings
{
    public const string Prefix = "SufiFinance.Payments.Reconciliation";

    public const string Hour = Prefix + ".Hour";
    public const string CheckPeriodMinutes = Prefix + ".CheckPeriodMinutes";
    public const string LockWaitSeconds = Prefix + ".LockWaitSeconds";
    public const string ReportPageSize = Prefix + ".ReportPageSize";
    public const string ReportMaxPages = Prefix + ".ReportMaxPages";

    public const string HourDefault = "3";
    public const string CheckPeriodMinutesDefault = "15";
    public const string LockWaitSecondsDefault = "50";
    public const string ReportPageSizeDefault = "100";
    public const string ReportMaxPagesDefault = "20";
}
