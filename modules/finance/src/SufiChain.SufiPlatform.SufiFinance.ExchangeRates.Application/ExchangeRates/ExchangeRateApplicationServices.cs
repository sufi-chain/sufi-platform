using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates;

public class ExchangeRateRefreshService : ITransientDependency
{
    private readonly IExchangeProviderConfigRepository _configs;
    private readonly IExchangeRateRepository _rates;
    private readonly IExchangeRateProviderRegistry _providers;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDataFilter _dataFilter;
    private readonly IGuidGenerator _guids;
    private readonly IClock _clock;
    private readonly ILogger<ExchangeRateRefreshService> _logger;

    public ExchangeRateRefreshService(IExchangeProviderConfigRepository configs, IExchangeRateRepository rates,
        IExchangeRateProviderRegistry providers, ICurrentTenant currentTenant, IDataFilter dataFilter,
        IGuidGenerator guids, IClock clock, ILogger<ExchangeRateRefreshService> logger)
    {
        _configs = configs;
        _rates = rates;
        _providers = providers;
        _currentTenant = currentTenant;
        _dataFilter = dataFilter;
        _guids = guids;
        _clock = clock;
        _logger = logger;
    }

    public async Task<int> RefreshAllAsync(CancellationToken cancellationToken = default)
    {
        List<ExchangeProviderConfig> configs;
        using (_dataFilter.Disable<IMultiTenant>())
        {
            configs = await _configs.GetActiveAsync(cancellationToken);
        }

        var count = 0;
        foreach (var config in configs)
        {
            using (_currentTenant.Change(config.TenantId))
            {
                count += (await RefreshAsync(config, cancellationToken)).ImportedRateCount;
            }
        }
        return count;
    }

    public async Task<ProviderOperationResultDto> TestAsync(ExchangeProviderConfig config,
        CancellationToken cancellationToken = default)
    {
        var checkedAt = _clock.Now;
        try
        {
            var success = await _providers.Get(config.ProviderKind).TestAsync(config, cancellationToken);
            config.RecordTest(success, checkedAt, success ? null : "Provider returned no rates.");
            await _configs.UpdateAsync(config, cancellationToken: cancellationToken);
            return new() { Success = success, CheckedAt = checkedAt, Error = config.LastError };
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Exchange-rate provider test failed for {ProviderKey}", config.ProviderKey);
            const string error = "Provider request failed.";
            config.RecordTest(false, checkedAt, error);
            await _configs.UpdateAsync(config, cancellationToken: cancellationToken);
            return new() { Success = false, CheckedAt = checkedAt, Error = error };
        }
    }

    public async Task<ProviderOperationResultDto> RefreshAsync(ExchangeProviderConfig config,
        CancellationToken cancellationToken = default)
    {
        var checkedAt = _clock.Now;
        if (!config.IsActive)
            throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.ProviderInactive);
        try
        {
            var imported = 0;
            foreach (var providerRate in await _providers.Get(config.ProviderKind).GetRatesAsync(config, cancellationToken))
            {
                if (providerRate.Rate <= 0) continue;
                var existing = (await _rates.GetCandidatesAsync(providerRate.FromCurrency, providerRate.ToCurrency,
                    cancellationToken)).FirstOrDefault(rate => rate.ProviderKey == config.ProviderKey && !rate.IsManual);
                var expiresAt = providerRate.ObservedAt.AddMinutes(config.MaxRateAgeMinutes);
                if (existing is null)
                {
                    existing = new ExchangeRate(_guids.Create(), _currentTenant.Id, providerRate.FromCurrency,
                        providerRate.ToCurrency, providerRate.Rate, config.ProviderKey, false, config.Priority,
                        providerRate.ObservedAt, expiresAt, _guids.Create());
                    await _rates.InsertAsync(existing, cancellationToken: cancellationToken);
                }
                else
                {
                    existing.Update(providerRate.Rate, config.ProviderKey, false, config.Priority,
                        providerRate.ObservedAt, expiresAt, _guids.Create());
                    await _rates.UpdateAsync(existing, cancellationToken: cancellationToken);
                }
                imported++;
            }
            config.RecordSuccess(checkedAt);
            await _configs.UpdateAsync(config, cancellationToken: cancellationToken);
            return new() { Success = true, ImportedRateCount = imported, CheckedAt = checkedAt };
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Exchange-rate provider refresh failed for {ProviderKey}", config.ProviderKey);
            const string error = "Provider request failed.";
            config.RecordFailure(checkedAt, error);
            await _configs.UpdateAsync(config, cancellationToken: cancellationToken);
            return new() { Success = false, CheckedAt = checkedAt, Error = error };
        }
    }
}

public class CurrencyConversionIntegrationService : ApplicationService, ICurrencyConversionIntegrationService
{
    private readonly IExchangeRateRepository _rates;
    private readonly IConversionQuoteRepository _quotes;
    private readonly IGuidGenerator _guids;
    private readonly ICurrentTenant _currentTenant;
    private readonly IClock _clock;

    public CurrencyConversionIntegrationService(IExchangeRateRepository rates, IConversionQuoteRepository quotes,
        IGuidGenerator guids, ICurrentTenant currentTenant, IClock clock)
    {
        _rates = rates;
        _quotes = quotes;
        _guids = guids;
        _currentTenant = currentTenant;
        _clock = clock;
    }

    public async Task<ConversionQuoteDto> CreateQuoteAsync(CreateConversionQuoteDto input)
    {
        if (input.Amount < 0) throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.InvalidAmount);
        var from = ExchangeRate.Normalize(input.FromCurrency);
        var to = ExchangeRate.Normalize(input.ToCurrency);
        if (from == to) throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.SameCurrency);
        var now = _clock.Now;
        var path = await FindPathAsync(from, to, now);
        if (path.Count == 0) throw await MissingOrStaleAsync(from, to, now);
        var rate = path.Aggregate(1m, (current, edge) => current * edge.Rate);
        var observedAt = path.Min(edge => edge.ObservedAt);
        var expiresAt = path.Min(edge => edge.ExpiresAt);
        var providerKey = string.Join("+", path.Select(edge => edge.ProviderKey).Distinct());
        var pathText = string.Join(">", new[] { from }.Concat(path.Select(edge => edge.To)));
        var quote = new ConversionQuote(_guids.Create(), _currentTenant.Id, from, to, input.Amount, rate,
            input.Precision, providerKey, observedAt, now, expiresAt, pathText);
        await _quotes.InsertAsync(quote);
        return Map(quote);
    }

    public async Task EnsureValidAsync(Guid quoteId) => (await _quotes.GetAsync(quoteId)).EnsureUsable(_clock.Now);

    private async Task<Volo.Abp.BusinessException> MissingOrStaleAsync(string from, string to, DateTime now)
    {
        var pair = (await _rates.GetCandidatesAsync(from, to))
            .Where(rate => (rate.FromCurrency == from && rate.ToCurrency == to) ||
                           (rate.FromCurrency == to && rate.ToCurrency == from))
            .ToList();
        var code = pair.Count > 0 && pair.All(rate => !rate.IsUsable(now))
            ? SufiFinanceExchangeRatesErrorCodes.RateStale
            : SufiFinanceExchangeRatesErrorCodes.RateNotFound;
        return new BusinessException(code)
            .WithData("FromCurrency", from)
            .WithData("ToCurrency", to);
    }

    private async Task<List<RateEdge>> FindPathAsync(string from, string to, DateTime now)
    {
        var active = (await _rates.GetActiveListAsync()).Where(rate => rate.IsUsable(now)).ToList();
        var edges = new List<RateEdge>();
        foreach (var rate in active.GroupBy(rate => $"{rate.FromCurrency}/{rate.ToCurrency}"))
        {
            var best = rate.OrderByDescending(item => item.IsManual).ThenBy(item => item.Priority)
                .ThenByDescending(item => item.ObservedAt).First();
            edges.Add(new(best.FromCurrency, best.ToCurrency, best.Rate, best.ProviderKey, best.ObservedAt, best.ExpiresAt));
            edges.Add(new(best.ToCurrency, best.FromCurrency, 1m / best.Rate, best.ProviderKey, best.ObservedAt, best.ExpiresAt));
        }
        AddIranianCurrencyEdges(edges, now);
        var queue = new Queue<(string Currency, List<RateEdge> Path)>();
        queue.Enqueue((from, []));
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
        while (queue.Count > 0)
        {
            var (currency, path) = queue.Dequeue();
            if (path.Count >= SufiFinanceExchangeRatesConsts.MaxPathLength) continue;
            foreach (var edge in edges.Where(edge => edge.From == currency))
            {
                var nextPath = path.Append(edge).ToList();
                if (edge.To == to) return nextPath;
                if (visited.Add(edge.To)) queue.Enqueue((edge.To, nextPath));
            }
        }
        return [];
    }

    private static void AddIranianCurrencyEdges(List<RateEdge> edges, DateTime now)
    {
        var expiry = now.AddYears(100);
        edges.Add(new("IRT", "IRR", 10m, "system", now, expiry));
        edges.Add(new("IRR", "IRT", 0.1m, "system", now, expiry));
        edges.Add(new("AIC", "USD", 1m, "system", now, expiry));
        edges.Add(new("USD", "AIC", 1m, "system", now, expiry));
    }

    private static ConversionQuoteDto Map(ConversionQuote quote) => new()
    {
        QuoteId = quote.Id, FromCurrency = quote.FromCurrency, ToCurrency = quote.ToCurrency,
        SourceAmount = quote.SourceAmount, Rate = quote.Rate, ResultAmount = quote.ResultAmount,
        ProviderKey = quote.ProviderKey, ObservedAt = quote.ObservedAt, ExpiresAt = quote.ExpiresAt,
        Precision = quote.Precision, Path = quote.Path.Split('>', StringSplitOptions.RemoveEmptyEntries)
    };

    private sealed record RateEdge(string From, string To, decimal Rate, string ProviderKey,
        DateTime ObservedAt, DateTime ExpiresAt);
}

// sufi-chain#483: listing rates needs the view permission (it was open to any caller).
[Authorize(SufiFinanceExchangeRatesPermissions.Default)]
public class ExchangeRateAppService : ApplicationService, IExchangeRateAppService
{
    private readonly IExchangeRateRepository _repository;
    private readonly ICurrencyConversionIntegrationService _conversion;
    private readonly IClock _clock;
    public ExchangeRateAppService(IExchangeRateRepository repository,
        ICurrencyConversionIntegrationService conversion, IClock clock)
    {
        _repository = repository; _conversion = conversion; _clock = clock;
    }

    public async Task<PagedResultDto<ExchangeRateDto>> GetListAsync(GetExchangeRatesInput input)
    {
        var now = _clock.Now;
        var items = await _repository.GetListAsync(input.ProviderKey, input.FromCurrency, input.ToCurrency,
            input.IsManual, input.SkipCount, input.MaxResultCount, input.IsFresh, now);
        var count = await _repository.GetCountAsync(input.ProviderKey, input.FromCurrency, input.ToCurrency,
            input.IsManual, input.IsFresh, now);
        return new(count, items.Select(rate => Map(rate, now)).ToList());
    }

    public Task<ConversionQuoteDto> CreateQuoteAsync(CreateConversionQuoteDto input) => _conversion.CreateQuoteAsync(input);

    internal static ExchangeRateDto Map(ExchangeRate rate, DateTime now) => new()
    {
        Id = rate.Id, FromCurrency = rate.FromCurrency, ToCurrency = rate.ToCurrency, Rate = rate.Rate,
        ProviderKey = rate.ProviderKey, ObservedAt = rate.ObservedAt, ExpiresAt = rate.ExpiresAt,
        IsManual = rate.IsManual, Notes = rate.Notes, IsFresh = rate.IsUsable(now)
    };
}

// sufi-chain#483: tenant-scoped. Viewing needs View (class level); each write also needs ManageRates.
[Authorize(SufiFinanceExchangeRatesPermissions.Default)]
public class AdminExchangeRateAppService : ApplicationService, IAdminExchangeRateAppService
{
    private readonly IExchangeRateRepository _repository;
    private readonly ExchangeRateRefreshService _refresh;
    private readonly IGuidGenerator _guids;
    private readonly ICurrentTenant _currentTenant;
    private readonly IClock _clock;
    public AdminExchangeRateAppService(IExchangeRateRepository repository, ExchangeRateRefreshService refresh,
        IGuidGenerator guids, ICurrentTenant currentTenant, IClock clock)
    {
        _repository = repository; _refresh = refresh; _guids = guids; _currentTenant = currentTenant; _clock = clock;
    }

    public async Task<PagedResultDto<ExchangeRateDto>> GetListAsync(GetExchangeRatesInput input)
    {
        var now = _clock.Now;
        var items = await _repository.GetListAsync(input.ProviderKey, input.FromCurrency, input.ToCurrency,
            input.IsManual, input.SkipCount, input.MaxResultCount, input.IsFresh, now);
        var count = await _repository.GetCountAsync(input.ProviderKey, input.FromCurrency, input.ToCurrency,
            input.IsManual, input.IsFresh, now);
        return new(count, items.Select(rate => ExchangeRateAppService.Map(rate, now)).ToList());
    }

    [Authorize(SufiFinanceExchangeRatesPermissions.ManageRates)]
    public async Task<ExchangeRateDto> CreateManualAsync(CreateManualExchangeRateDto input)
    {
        var now = _clock.Now;
        var rate = new ExchangeRate(_guids.Create(), _currentTenant.Id, input.FromCurrency, input.ToCurrency,
            input.Rate, "manual", true, int.MinValue, now, input.ExpiresAt, _guids.Create(), input.Notes);
        await _repository.InsertAsync(rate);
        return ExchangeRateAppService.Map(rate, now);
    }

    [Authorize(SufiFinanceExchangeRatesPermissions.ManageRates)]
    public async Task<ExchangeRateDto> UpdateManualAsync(Guid id, UpdateManualExchangeRateDto input)
    {
        var rate = await _repository.GetAsync(id);
        EnsureManual(rate);
        var now = _clock.Now;
        rate.Update(input.Rate, rate.ProviderKey, true, rate.Priority, now, input.ExpiresAt, _guids.Create(), input.Notes);
        await _repository.UpdateAsync(rate);
        return ExchangeRateAppService.Map(rate, now);
    }

    [Authorize(SufiFinanceExchangeRatesPermissions.ManageRates)]
    public async Task DeleteManualAsync(Guid id)
    {
        var rate = await _repository.GetAsync(id);
        EnsureManual(rate);
        await _repository.DeleteAsync(rate);
    }

    private static void EnsureManual(ExchangeRate rate)
    {
        if (!rate.IsManual)
        {
            throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.ManualRateOnly)
                .WithData("ProviderKey", rate.ProviderKey);
        }
    }

    [Authorize(SufiFinanceExchangeRatesPermissions.ManageRates)]
    public Task<int> RefreshAsync() => _refresh.RefreshAllAsync();
}

// sufi-chain#483: tenant-scoped. Viewing needs View (class level); each write also needs ManageProviders.
[Authorize(SufiFinanceExchangeRatesPermissions.Default)]
public class ProviderConfigurationAppService : ApplicationService, IProviderConfigurationAppService
{
    private readonly IExchangeProviderConfigRepository _repository;
    private readonly ExchangeRateRefreshService _refresh;
    private readonly IGuidGenerator _guids;
    private readonly ICurrentTenant _currentTenant;
    private readonly IExchangeProviderSettingProtector _settingProtector;
    public ProviderConfigurationAppService(IExchangeProviderConfigRepository repository,
        ExchangeRateRefreshService refresh, IGuidGenerator guids, ICurrentTenant currentTenant,
        IExchangeProviderSettingProtector settingProtector)
    {
        _repository = repository; _refresh = refresh; _guids = guids; _currentTenant = currentTenant;
        _settingProtector = settingProtector;
    }

    public async Task<PagedResultDto<ProviderConfigurationDto>> GetListAsync(GetProviderConfigurationsInput input)
    {
        var query = (await _repository.GetQueryableAsync()).WhereIf(!string.IsNullOrWhiteSpace(input.Filter),
            item => item.ProviderKey.Contains(input.Filter!) || item.DisplayName.Contains(input.Filter!))
            .WhereIf(input.ProviderKind.HasValue, item => item.ProviderKind == input.ProviderKind)
            .WhereIf(input.IsActive.HasValue, item => item.IsActive == input.IsActive);
        var count = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(query.OrderBy(item => item.Priority)
            .Skip(input.SkipCount).Take(input.MaxResultCount));
        return new(count, items.Select(Map).ToList());
    }

    [Authorize(SufiFinanceExchangeRatesPermissions.ManageProviders)]
    public async Task<ProviderConfigurationDto> CreateAsync(CreateProviderConfigurationDto input)
    {
        if (await _repository.FindByKeyAsync(input.ProviderKey) is not null)
            throw new BusinessException(SufiFinanceExchangeRatesErrorCodes.ProviderKeyAlreadyExists)
                .WithData("ProviderKey", input.ProviderKey);
        var config = new ExchangeProviderConfig(_guids.Create(), _currentTenant.Id, input.ProviderKey,
            input.ProviderKind, input.DisplayName, input.ApiBaseUrl);
        Configure(config, input.DisplayName, input.ApiBaseUrl, input.Settings, input.SupportedPairs,
            input.Priority, input.RefreshMinutes, input.MaxRateAgeMinutes, input.IsActive);
        await _repository.InsertAsync(config);
        return Map(config);
    }

    [Authorize(SufiFinanceExchangeRatesPermissions.ManageProviders)]
    public async Task<ProviderConfigurationDto> UpdateAsync(Guid id, UpdateProviderConfigurationDto input)
    {
        var config = await _repository.GetAsync(id);
        Configure(config, input.DisplayName, input.ApiBaseUrl, input.Settings, input.SupportedPairs,
            input.Priority, input.RefreshMinutes, input.MaxRateAgeMinutes, input.IsActive);
        await _repository.UpdateAsync(config);
        return Map(config);
    }

    [Authorize(SufiFinanceExchangeRatesPermissions.ManageProviders)]
    public async Task<ProviderOperationResultDto> TestAsync(Guid id) => await _refresh.TestAsync(await _repository.GetAsync(id));

    [Authorize(SufiFinanceExchangeRatesPermissions.ManageProviders)]
    public async Task<ProviderOperationResultDto> RefreshAsync(Guid id) => await _refresh.RefreshAsync(await _repository.GetAsync(id));

    private void Configure(ExchangeProviderConfig config, string name, string url, string? settings,
        IEnumerable<string> pairs, int priority, int refreshMinutes, int maxAge, bool active)
    {
        var protectedSettings = string.IsNullOrWhiteSpace(settings)
            ? config.Settings
            : _settingProtector.Protect(ParseSettings(settings));
        config.Configure(name, url, protectedSettings, pairs, priority, refreshMinutes, maxAge, active);
    }

    private static Dictionary<string, string> ParseSettings(string? settings) =>
        string.IsNullOrWhiteSpace(settings)
            ? []
            : JsonSerializer.Deserialize<Dictionary<string, string>>(settings) ?? [];

    private static ProviderConfigurationDto Map(ExchangeProviderConfig item) => new()
    {
        Id = item.Id, ProviderKey = item.ProviderKey, DisplayName = item.DisplayName,
        ProviderKind = item.ProviderKind, IsActive = item.IsActive, Priority = item.Priority,
        ApiBaseUrl = item.ApiBaseUrl, MaskedSettings = item.Settings.Count == 0 ? null : "••••••••",
        SupportedPairs = item.SupportedPairs, RefreshMinutes = item.RefreshMinutes,
        MaxRateAgeMinutes = item.MaxRateAgeMinutes, LastSuccessfulRefresh = item.LastSuccessfulRefresh,
        LastTestedAt = item.LastTestedAt, LastTestSucceeded = item.LastTestSucceeded,
        LastError = item.LastError, ConsecutiveFailures = item.ConsecutiveFailures
    };
}
