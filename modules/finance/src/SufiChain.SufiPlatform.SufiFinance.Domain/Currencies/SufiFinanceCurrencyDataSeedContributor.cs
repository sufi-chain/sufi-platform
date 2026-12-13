using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiFinance.Currencies;

public class SufiFinanceCurrencyDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const int AiCreditPrecision = 2;

    private readonly ISufiFinanceCurrencyRepository _repository;
    private readonly SufiFinanceCurrencyManager _manager;
    private readonly ICurrentTenant _currentTenant;

    public SufiFinanceCurrencyDataSeedContributor(ISufiFinanceCurrencyRepository repository, SufiFinanceCurrencyManager manager, ICurrentTenant currentTenant)
    {
        _repository = repository;
        _manager = manager;
        _currentTenant = currentTenant;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        using (_currentTenant.Change(context.TenantId))
        {
            await SeedAsync(SufiFinanceCurrencyCodes.Irr, "Iranian Rial", "﷼", 0);
            await SeedAsync(SufiFinanceCurrencyCodes.Irt, "Iranian Toman", "تومان", 0, SufiFinanceCurrencyCodes.Irr, 10m);
            await SeedAsync(SufiFinanceCurrencyCodes.Usd, "US Dollar", "$", 2);
            await SeedAsync(SufiFinanceCurrencyCodes.Eur, "Euro", "€", 2);
            await SeedAsync(SufiFinanceCurrencyCodes.Gbp, "Pound Sterling", "£", 2);
            await SeedAsync(SufiFinanceCurrencyCodes.Aed, "UAE Dirham", "د.إ", 2);
            await SeedAsync(SufiFinanceCurrencyCodes.Try, "Turkish Lira", "₺", 2);
            await SeedAsync(SufiFinanceCurrencyCodes.Usdt, "Tether", "₮", 6);
            // AIC: 1 AIC = 1 USD, 2 decimal places, half-away-from-zero (CurrencyRoundingMode.AwayFromZero).
            await SeedAiCreditAsync();
        }
    }

    private async Task SeedAiCreditAsync()
    {
        var existing = await _repository.FindByCodeAsync(SufiFinanceCurrencyCodes.Aic);
        if (existing is null)
        {
            var currency = await _manager.CreateAsync(
                SufiFinanceCurrencyCodes.Aic,
                "AI Credit",
                "cr",
                AiCreditPrecision,
                CurrencyRoundingMode.AwayFromZero,
                SufiFinanceCurrencyCodes.Usd,
                1m);
            await _repository.InsertAsync(currency, autoSave: true);
            return;
        }

        if (existing.Precision == AiCreditPrecision
            && existing.RoundingMode == CurrencyRoundingMode.AwayFromZero
            && existing.BaseUnitCode == SufiFinanceCurrencyCodes.Usd
            && existing.BaseUnitRatio == 1m)
        {
            return;
        }

        existing.SetDetails(existing.Name, existing.Symbol, AiCreditPrecision, CurrencyRoundingMode.AwayFromZero);
        existing.SetUnitRelationship(SufiFinanceCurrencyCodes.Usd, 1m);
        await _repository.UpdateAsync(existing, autoSave: true);
    }

    private async Task SeedAsync(string code, string name, string symbol, int precision, string? baseUnitCode = null, decimal ratio = 1m)
    {
        if (await _repository.FindByCodeAsync(code) is not null) return;
        var currency = await _manager.CreateAsync(code, name, symbol, precision, CurrencyRoundingMode.ToEven, baseUnitCode, ratio);
        await _repository.InsertAsync(currency, autoSave: true);
    }
}
