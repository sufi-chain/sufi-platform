using Volo.Abp.DependencyInjection;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public sealed class PaymentReconciliationOptions
{
    public int Hour { get; init; }
    public int CheckPeriodMinutes { get; init; }
    public int LockWaitSeconds { get; init; }
    public int ReportPageSize { get; init; }
    public int ReportMaxPages { get; init; }

    public int CheckPeriodMilliseconds => ZarinPalRecoveryPeriods.MillisecondsFromMinutes(CheckPeriodMinutes);
    public TimeSpan LockWait => TimeSpan.FromSeconds(LockWaitSeconds);
}

public class PaymentReconciliationSettingsReader : ITransientDependency
{
    private readonly ISettingProvider _settings;

    public PaymentReconciliationSettingsReader(ISettingProvider settings)
    {
        _settings = settings;
    }

    public virtual async Task<PaymentReconciliationOptions> GetAsync()
    {
        return new PaymentReconciliationOptions
        {
            Hour = await ReadAsync(PaymentReconciliationSettings.Hour, PaymentReconciliationSettings.HourDefault, 0, 23),
            CheckPeriodMinutes = await ReadAsync(PaymentReconciliationSettings.CheckPeriodMinutes, PaymentReconciliationSettings.CheckPeriodMinutesDefault, 1, 1440),
            LockWaitSeconds = await ReadAsync(PaymentReconciliationSettings.LockWaitSeconds, PaymentReconciliationSettings.LockWaitSecondsDefault, 1, 600),
            ReportPageSize = await ReadAsync(PaymentReconciliationSettings.ReportPageSize, PaymentReconciliationSettings.ReportPageSizeDefault, 1, 100),
            ReportMaxPages = await ReadAsync(PaymentReconciliationSettings.ReportMaxPages, PaymentReconciliationSettings.ReportMaxPagesDefault, 1, 50)
        };
    }

    private async Task<int> ReadAsync(string name, string fallback, int minimum, int maximum)
    {
        var raw = await _settings.GetOrNullAsync(name);
        return ZarinPalRecoveryPeriods.ReadBounded(raw, fallback, minimum, maximum);
    }
}
