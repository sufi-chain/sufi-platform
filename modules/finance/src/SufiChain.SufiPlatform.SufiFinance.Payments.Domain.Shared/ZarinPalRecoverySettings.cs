namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>
/// ZarinPal callback recovery and daily reconciliation. Off until an operator sets
/// <see cref="Enabled"/> to true. Every interval used by that behavior is a setting.
/// </summary>
public static class ZarinPalRecoverySettings
{
    public const string Prefix = "SufiFinance.Payments.ZarinPalRecovery";

    public const string Enabled = Prefix + ".Enabled";
    public const string HttpTimeoutSeconds = Prefix + ".HttpTimeoutSeconds";
    public const string VerifyRetryPeriodMinutes = Prefix + ".VerifyRetryPeriodMinutes";
    public const string VerifyRetryIdleMinutes = Prefix + ".VerifyRetryIdleMinutes";
    public const string MaximumVerifyAttempts = Prefix + ".MaximumVerifyAttempts";
    public const string InquiryPeriodMinutes = Prefix + ".InquiryPeriodMinutes";
    public const string ExpiryScanPeriodSeconds = Prefix + ".ExpiryScanPeriodSeconds";
    public const string MinimumTimeoutMinutes = Prefix + ".MinimumTimeoutMinutes";
    public const string ExpiryReverifyAttempts = Prefix + ".ExpiryReverifyAttempts";
    public const string ReconciliationHour = Prefix + ".ReconciliationHour";
    public const string ReconciliationCheckPeriodMinutes = Prefix + ".ReconciliationCheckPeriodMinutes";
    public const string LockWaitSeconds = Prefix + ".LockWaitSeconds";
    public const string ReportPageSize = Prefix + ".ReportPageSize";
    public const string ReportMaxPages = Prefix + ".ReportMaxPages";

    public const string EnabledDefault = "false";
    public const string HttpTimeoutSecondsDefault = "20";
    public const string VerifyRetryPeriodMinutesDefault = "5";
    public const string VerifyRetryIdleMinutesDefault = "5";
    public const string MaximumVerifyAttemptsDefault = "3";
    public const string InquiryPeriodMinutesDefault = "10";
    public const string ExpiryScanPeriodSecondsDefault = "60";
    public const string MinimumTimeoutMinutesDefault = "20";
    public const string ExpiryReverifyAttemptsDefault = "3";
    public const string ReconciliationHourDefault = "3";
    public const string ReconciliationCheckPeriodMinutesDefault = "15";
    public const string LockWaitSecondsDefault = "50";
    public const string ReportPageSizeDefault = "100";
    public const string ReportMaxPagesDefault = "20";
}

/// <summary>
/// How long a bank transfer with no reference stays open. Tenant or global.
/// </summary>
public static class ManualTransferSettings
{
    public const string ExpiryHours = "SufiFinance.Payments.ManualTransferExpiryHours";
    public const string ExpiryHoursDefault = "72";

    /// <summary>Stored on the payment failure reason when the payer cancels.</summary>
    public const string CancelledByPayer = "CancelledByPayer";

    /// <summary>Stored when a transfer with no reference passes <see cref="ExpiryHours"/>.</summary>
    public const string Expired = "ManualTransferExpired";

    /// <summary>Message key the manual provider stores when an admin rejects.</summary>
    public const string RejectedByAdmin = "Payments:Provider:Manual:Rejected";
}

public static class ZarinPalRecoveryPeriods
{
    public static int ReadBounded(string? raw, string fallback, int minimum, int maximum)
    {
        if (!int.TryParse(raw, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var value)
            || value < minimum
            || value > maximum)
        {
            value = int.Parse(fallback, System.Globalization.CultureInfo.InvariantCulture);
        }

        return value;
    }

    public static int MillisecondsFromMinutes(int minutes) => checked(minutes * 60 * 1000);

    public static int MillisecondsFromSeconds(int seconds) => checked(seconds * 1000);
}
