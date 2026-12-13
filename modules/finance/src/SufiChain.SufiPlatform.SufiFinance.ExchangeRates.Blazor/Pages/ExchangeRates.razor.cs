using System.Globalization;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Pages;

public partial class ExchangeRates : SufiFinanceExchangeRatesComponentBase
{
    protected static class LoadingKeys { public const string Load = "load"; public const string Quote = "quote"; }
    private IExchangeRateAppService AppService => LazyGetRequiredService(ref _appService);
    private IExchangeRateAppService? _appService;
    protected SbDataGrid<ExchangeRateDto>? _grid;
    protected long _totalCount;
    protected int _pageIndex;
    protected int _pageSize = 20;
    protected string? _fromCurrency;
    protected string? _toCurrency;
    protected string? _providerKey;
    protected string _freshness = string.Empty;
    protected CreateConversionQuoteDto _quoteInput = new() { Amount = 1, Precision = 2 };
    protected ConversionQuoteDto? _quote;
    protected string? _quoteError;

    protected async Task<SbDataResponse<ExchangeRateDto>> LoadAsync(SbDataRequest request)
    {
        var result = await AppService.GetListAsync(new GetExchangeRatesInput { FromCurrency = Normalize(_fromCurrency), ToCurrency = Normalize(_toCurrency), ProviderKey = string.IsNullOrWhiteSpace(_providerKey) ? null : _providerKey.Trim(), IsFresh = bool.TryParse(_freshness, out var fresh) ? fresh : null, Sorting = "ObservedAt DESC", SkipCount = request.PageIndex * request.PageSize, MaxResultCount = request.PageSize });
        _totalCount = result.TotalCount;
        return new(result.Items, result.TotalCount);
    }
    protected Task RefreshAsync() => ExecuteWithLoadingAsync(() => _grid?.RefreshDataAsync() ?? Task.CompletedTask, LoadingKeys.Load);
    protected Task ApplyFiltersAsync() { _pageIndex = 0; return RefreshAsync(); }
    protected Task OnFreshnessChangedAsync(string? value) { _freshness = value ?? string.Empty; return Task.CompletedTask; }
    protected Task OnFromChangedAsync(string? value) { _fromCurrency = string.IsNullOrWhiteSpace(value) ? null : value; return Task.CompletedTask; }
    protected Task OnToChangedAsync(string? value) { _toCurrency = string.IsNullOrWhiteSpace(value) ? null : value; return Task.CompletedTask; }
    protected Task OnQuoteFromChangedAsync(string? value) { _quoteInput.FromCurrency = value ?? string.Empty; ClearQuote(); return Task.CompletedTask; }
    protected Task OnQuoteToChangedAsync(string? value) { _quoteInput.ToCurrency = value ?? string.Empty; ClearQuote(); return Task.CompletedTask; }
    protected Task OnPageChangedAsync(int value) { _pageIndex = value; return RefreshAsync(); }
    protected Task OnPageSizeChangedAsync(int value) { _pageSize = value; _pageIndex = 0; return RefreshAsync(); }
    protected Task CreateQuoteAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (_quoteInput.Amount <= 0 || string.IsNullOrWhiteSpace(_quoteInput.FromCurrency) || string.IsNullOrWhiteSpace(_quoteInput.ToCurrency))
        {
            ClearQuote();
            await Message.WarnAsync(L["ExchangeRates:InvalidQuote"]);
            return;
        }
        _quoteInput.FromCurrency = Normalize(_quoteInput.FromCurrency)!;
        _quoteInput.ToCurrency = Normalize(_quoteInput.ToCurrency)!;
        try
        {
            _quote = await AppService.CreateQuoteAsync(_quoteInput);
            _quoteError = null;
        }
        catch (BusinessException exception) when (exception.Code is SufiFinanceExchangeRatesErrorCodes.RateNotFound or SufiFinanceExchangeRatesErrorCodes.RateStale)
        {
            _quote = null;
            _quoteError = Describe(exception);
        }
    }, LoadingKeys.Quote);
    protected void ClearQuote() { _quote = null; _quoteError = null; }
    private string Describe(BusinessException exception)
    {
        var text = L[exception.Code!].Value;
        foreach (var key in exception.Data.Keys)
        {
            var name = key?.ToString();
            if (string.IsNullOrEmpty(name)) continue;
            text = text.Replace("{" + name + "}", Convert.ToString(exception.Data[key], CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase);
        }
        return text;
    }
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
