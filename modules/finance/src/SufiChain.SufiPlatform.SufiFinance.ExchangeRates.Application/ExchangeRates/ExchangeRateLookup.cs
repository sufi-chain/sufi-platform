using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class ExchangeRateLookup : IExchangeRateLookup, ITransientDependency
{
    private readonly IExchangeRateRepository _rates;
    private readonly ISettingProvider _settings;
    private readonly IDataFilter _dataFilter;
    private readonly ICurrentTenant _currentTenant;

    public ExchangeRateLookup(
        IExchangeRateRepository rates,
        ISettingProvider settings,
        IDataFilter dataFilter,
        ICurrentTenant currentTenant)
    {
        _rates = rates;
        _settings = settings;
        _dataFilter = dataFilter;
        _currentTenant = currentTenant;
    }

    public virtual async Task<decimal?> FindManualUsableRateAsync(
        string fromCurrency,
        string toCurrency,
        DateTime asOf,
        CancellationToken cancellationToken = default)
    {
        var from = ExchangeRate.Normalize(fromCurrency);
        var to = ExchangeRate.Normalize(toCurrency);
        var hostRate = UsdIrrManualRate.Quote(
            UsdIrrManualRate.ParseIrrPerUsd(await _settings.GetOrNullAsync(SufiFinanceSettings.UsdToIrrRate)),
            from,
            to);
        if (hostRate.HasValue)
        {
            return hostRate;
        }

        // GetCandidatesAsync is bidirectional and tenant-filtered. A tenant reading the host's
        // manual USD rate (sufi-chain#565) must see TenantId null rows, and must not treat the
        // reverse pair's rate as the forward price.
        List<ExchangeRate> candidates;
        using (_dataFilter.Disable<IMultiTenant>())
        {
            candidates = await _rates.GetCandidatesAsync(from, to, cancellationToken);
        }

        var tenantId = _currentTenant.Id;
        var best = candidates
            .Where(rate => rate.IsManual && rate.IsUsable(asOf))
            .Where(rate => rate.FromCurrency == from && rate.ToCurrency == to)
            .Where(rate => rate.TenantId == null || rate.TenantId == tenantId)
            .OrderBy(rate => rate.TenantId == null ? 0 : 1)
            .ThenByDescending(rate => rate.ObservedAt)
            .ThenByDescending(rate => rate.Priority)
            .FirstOrDefault();
        return best?.Rate;
    }

    public virtual async Task<decimal?> FindHostManualUsableRateAsync(
        string fromCurrency,
        string toCurrency,
        DateTime asOf,
        CancellationToken cancellationToken = default)
    {
        // Host billing (AI credits, SaaS invoices the host issues) must not see the caller's tenant.
        // The multi-tenant filter stays on, so the repository returns host rows only.
        using (_currentTenant.Change(null))
        {
            var from = ExchangeRate.Normalize(fromCurrency);
            var to = ExchangeRate.Normalize(toCurrency);
            var hostSetting = UsdIrrManualRate.Quote(
                UsdIrrManualRate.ParseIrrPerUsd(await _settings.GetOrNullAsync(SufiFinanceSettings.UsdToIrrRate)),
                from,
                to);
            if (hostSetting.HasValue)
            {
                return hostSetting;
            }

            var candidates = await _rates.GetCandidatesAsync(from, to, cancellationToken);
            var best = candidates
                .Where(rate => rate.TenantId == null)
                .Where(rate => rate.IsManual && rate.IsUsable(asOf))
                .Where(rate => rate.FromCurrency == from && rate.ToCurrency == to)
                .OrderByDescending(rate => rate.ObservedAt)
                .ThenByDescending(rate => rate.Priority)
                .FirstOrDefault();
            return best?.Rate;
        }
    }
}
