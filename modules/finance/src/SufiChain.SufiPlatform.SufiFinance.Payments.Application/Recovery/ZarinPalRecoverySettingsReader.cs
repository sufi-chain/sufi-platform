using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public sealed class ZarinPalRecoveryOptions
{
    public bool Enabled { get; init; }
    public int VerifyRetryPeriodMinutes { get; init; }
    public int VerifyRetryIdleMinutes { get; init; }
    public int MaximumVerifyAttempts { get; init; }
    public int InquiryPeriodMinutes { get; init; }
    public int ExpiryScanPeriodSeconds { get; init; }
    public int MinimumTimeoutMinutes { get; init; }
    public int ExpiryReverifyAttempts { get; init; }
    public int ReconciliationHour { get; init; }
    public int ReconciliationCheckPeriodMinutes { get; init; }
    public int LockWaitSeconds { get; init; }
    public int ReportPageSize { get; init; }
    public int ReportMaxPages { get; init; }

    public int VerifyRetryPeriodMilliseconds => ZarinPalRecoveryPeriods.MillisecondsFromMinutes(VerifyRetryPeriodMinutes);
    public int InquiryPeriodMilliseconds => ZarinPalRecoveryPeriods.MillisecondsFromMinutes(InquiryPeriodMinutes);
    public int ExpiryScanPeriodMilliseconds => ZarinPalRecoveryPeriods.MillisecondsFromSeconds(ExpiryScanPeriodSeconds);
    public int ReconciliationCheckPeriodMilliseconds => ZarinPalRecoveryPeriods.MillisecondsFromMinutes(ReconciliationCheckPeriodMinutes);
    public TimeSpan LockWait => TimeSpan.FromSeconds(LockWaitSeconds);
}

public class ZarinPalRecoverySettingsReader : ITransientDependency
{
    private readonly ISettingProvider _settings;

    public ZarinPalRecoverySettingsReader(ISettingProvider settings)
    {
        _settings = settings;
    }

    public virtual async Task<ZarinPalRecoveryOptions> GetAsync()
    {
        var enabled = await _settings.GetOrNullAsync(ZarinPalRecoverySettings.Enabled);
        return new ZarinPalRecoveryOptions
        {
            Enabled = string.Equals(enabled, "true", StringComparison.OrdinalIgnoreCase),
            VerifyRetryPeriodMinutes = await ReadAsync(ZarinPalRecoverySettings.VerifyRetryPeriodMinutes, ZarinPalRecoverySettings.VerifyRetryPeriodMinutesDefault, 1, 1440),
            VerifyRetryIdleMinutes = await ReadAsync(ZarinPalRecoverySettings.VerifyRetryIdleMinutes, ZarinPalRecoverySettings.VerifyRetryIdleMinutesDefault, 1, 1440),
            MaximumVerifyAttempts = await ReadAsync(ZarinPalRecoverySettings.MaximumVerifyAttempts, ZarinPalRecoverySettings.MaximumVerifyAttemptsDefault, 1, 20),
            InquiryPeriodMinutes = await ReadAsync(ZarinPalRecoverySettings.InquiryPeriodMinutes, ZarinPalRecoverySettings.InquiryPeriodMinutesDefault, 1, 1440),
            ExpiryScanPeriodSeconds = await ReadAsync(ZarinPalRecoverySettings.ExpiryScanPeriodSeconds, ZarinPalRecoverySettings.ExpiryScanPeriodSecondsDefault, 1, 3600),
            MinimumTimeoutMinutes = await ReadAsync(ZarinPalRecoverySettings.MinimumTimeoutMinutes, ZarinPalRecoverySettings.MinimumTimeoutMinutesDefault, 1, 1440),
            ExpiryReverifyAttempts = await ReadAsync(ZarinPalRecoverySettings.ExpiryReverifyAttempts, ZarinPalRecoverySettings.ExpiryReverifyAttemptsDefault, 1, 20),
            ReconciliationHour = await ReadAsync(ZarinPalRecoverySettings.ReconciliationHour, ZarinPalRecoverySettings.ReconciliationHourDefault, 0, 23),
            ReconciliationCheckPeriodMinutes = await ReadAsync(ZarinPalRecoverySettings.ReconciliationCheckPeriodMinutes, ZarinPalRecoverySettings.ReconciliationCheckPeriodMinutesDefault, 1, 1440),
            LockWaitSeconds = await ReadAsync(ZarinPalRecoverySettings.LockWaitSeconds, ZarinPalRecoverySettings.LockWaitSecondsDefault, 1, 600),
            ReportPageSize = await ReadAsync(ZarinPalRecoverySettings.ReportPageSize, ZarinPalRecoverySettings.ReportPageSizeDefault, 1, 100),
            ReportMaxPages = await ReadAsync(ZarinPalRecoverySettings.ReportMaxPages, ZarinPalRecoverySettings.ReportMaxPagesDefault, 1, 50)
        };
    }

    private async Task<int> ReadAsync(string name, string fallback, int minimum, int maximum)
    {
        var raw = await _settings.GetOrNullAsync(name);
        return ZarinPalRecoveryPeriods.ReadBounded(raw, fallback, minimum, maximum);
    }
}
