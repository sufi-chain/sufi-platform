using System.Globalization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

/// <summary>
/// Fails stale bank transfers that have no reference. Redirected gateway payments stay on
/// <see cref="ZarinPalRecoveryCoordinator.ExpireDueAsync"/>.
/// </summary>
public class ManualTransferExpiry : ITransientDependency
{
    public const int BatchSize = 200;

    private readonly IPaymentRequestRepository _payments;
    private readonly ISettingProvider _settings;
    private readonly IClock _clock;
    private readonly IGuidGenerator _guids;
    private readonly IAsyncQueryableExecuter _asyncExecuter;
    private readonly ICurrentTenant _currentTenant;

    public ManualTransferExpiry(
        IPaymentRequestRepository payments,
        ISettingProvider settings,
        IClock clock,
        IGuidGenerator guids,
        IAsyncQueryableExecuter asyncExecuter,
        ICurrentTenant currentTenant)
    {
        _payments = payments;
        _settings = settings;
        _clock = clock;
        _guids = guids;
        _asyncExecuter = asyncExecuter;
        _currentTenant = currentTenant;
    }

    public static bool IsStale(PaymentRequest payment, DateTime now, int hours) =>
        payment.Status == PaymentStatus.PendingManual
        && payment.ManualTransferReference.IsNullOrWhiteSpace()
        && payment.CreationTime <= now.AddHours(-hours);

    /// <summary>The ZarinPal expiry query: redirected payments whose gateway timeout has passed.</summary>
    public static bool IsOnlineRedirectDue(PaymentRequest payment, DateTime now) =>
        payment.Status == PaymentStatus.Redirected && payment.ExpiresAt <= now;

    public virtual async Task ExpireStaleAsync(CancellationToken cancellationToken = default)
    {
        var query = await _payments.GetQueryableAsync();
        var candidates = await _asyncExecuter.ToListAsync(query
            .Where(payment => payment.Status == PaymentStatus.PendingManual
                && (payment.ManualTransferReference == null || payment.ManualTransferReference == ""))
            .OrderBy(payment => payment.CreationTime)
            .Take(BatchSize), cancellationToken);

        foreach (var payment in candidates)
        {
            using (_currentTenant.Change(payment.TenantId))
            {
                var hours = await ReadHoursAsync();
                if (!IsStale(payment, _clock.Now, hours))
                {
                    continue;
                }

                payment.Fail(ManualTransferSettings.Expired, _guids.Create(), _clock.Now);
                await _payments.UpdateAsync(payment, cancellationToken: cancellationToken);
            }
        }
    }

    private async Task<int> ReadHoursAsync()
    {
        var raw = await _settings.GetOrNullAsync(ManualTransferSettings.ExpiryHours);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hours) && hours > 0
            ? hours
            : int.Parse(ManualTransferSettings.ExpiryHoursDefault, CultureInfo.InvariantCulture);
    }
}
