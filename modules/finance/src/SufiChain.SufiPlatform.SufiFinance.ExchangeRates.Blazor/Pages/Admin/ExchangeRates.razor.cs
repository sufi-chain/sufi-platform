using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Blazor;
using SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Permissions;

namespace SufiChain.SufiPlatform.SufiFinance.ExchangeRates.Pages.Admin;

public partial class ExchangeRates : SufiFinanceExchangeRatesComponentBase
{
    protected static class LoadingKeys { public const string RefreshAll = "refresh-all"; public const string SaveManual = "save-manual"; public const string SaveProvider = "save-provider"; }
    private IAdminExchangeRateAppService RateService => LazyGetRequiredService(ref _rateService);
    private IAdminExchangeRateAppService? _rateService;
    private IProviderConfigurationAppService ProviderService => LazyGetRequiredService(ref _providerService);
    private IProviderConfigurationAppService? _providerService;
    protected SbDataGrid<ExchangeRateDto>? _rateGrid;
    protected SbDataGrid<ProviderConfigurationDto>? _providerGrid;
    protected bool _manualOpen;
    protected bool _providerOpen;
    protected Guid? _editingManualId;
    protected Guid? _editingProviderId;
    protected CreateManualExchangeRateDto _manual = new();
    protected DateOnly? _expiresOn;
    protected CreateProviderConfigurationDto _provider = new();
    protected string _supportedPairsText = string.Empty;
    protected string _credentialsJson = string.Empty;
    protected bool _accessChecked;
    protected bool _canView;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _canView = await IsGrantedAsync(SufiFinanceExchangeRatesPermissions.Default);
        _accessChecked = true;
    }


    protected async Task<SbDataResponse<ExchangeRateDto>> LoadRatesAsync(SbDataRequest request) { var result = await RateService.GetListAsync(new GetExchangeRatesInput { Sorting = "ObservedAt DESC", SkipCount = request.PageIndex * request.PageSize, MaxResultCount = request.PageSize }); return new(result.Items, result.TotalCount); }
    protected async Task<SbDataResponse<ProviderConfigurationDto>> LoadProvidersAsync(SbDataRequest request) { var result = await ProviderService.GetListAsync(new GetProviderConfigurationsInput { Sorting = "Priority, Name", SkipCount = request.PageIndex * request.PageSize, MaxResultCount = request.PageSize }); return new(result.Items, result.TotalCount); }
    protected Task RefreshAllAsync() => ExecuteWithLoadingAsync(async () => { var count = await RateService.RefreshAsync(); await Message.SuccessAsync(L["ExchangeRates:RatesRefreshed", count]); await RefreshGridsAsync(); }, LoadingKeys.RefreshAll);
    protected Task OnManualFromChangedAsync(string? value) { _manual.FromCurrency = value ?? string.Empty; return Task.CompletedTask; }
    protected Task OnManualToChangedAsync(string? value) { _manual.ToCurrency = value ?? string.Empty; return Task.CompletedTask; }
    protected Task OpenManualAsync() { _editingManualId = null; _manual = new(); _expiresOn = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)); _manualOpen = true; return Task.CompletedTask; }
    protected Task EditManualAsync(ExchangeRateDto item) { _editingManualId = item.Id; _manual = new() { FromCurrency = item.FromCurrency, ToCurrency = item.ToCurrency, Rate = item.Rate, Notes = item.Notes, ExpiresAt = item.ExpiresAt }; _expiresOn = DateOnly.FromDateTime(item.ExpiresAt); _manualOpen = true; return Task.CompletedTask; }
    protected Task SaveManualAsync() => ExecuteWithLoadingAsync(async () => { if (_expiresOn is null || _manual.Rate <= 0 || string.IsNullOrWhiteSpace(_manual.FromCurrency) || string.IsNullOrWhiteSpace(_manual.ToCurrency)) { await Message.WarnAsync(L["ExchangeRates:InvalidManualRate"]); return; } _manual.ExpiresAt = _expiresOn.Value.ToDateTime(new TimeOnly(23, 59), DateTimeKind.Utc); _manual.FromCurrency = Normalize(_manual.FromCurrency); _manual.ToCurrency = Normalize(_manual.ToCurrency); if (_editingManualId is { } id) await RateService.UpdateManualAsync(id, new UpdateManualExchangeRateDto { Rate = _manual.Rate, ExpiresAt = _manual.ExpiresAt, Notes = _manual.Notes }); else await RateService.CreateManualAsync(_manual); _manualOpen = false; await Message.SuccessAsync(L[_editingManualId is null ? "ExchangeRates:ManualRateSaved" : "ExchangeRates:ManualRateUpdated"]); await (_rateGrid?.RefreshDataAsync() ?? Task.CompletedTask); }, LoadingKeys.SaveManual);
    protected Task DeleteManualAsync(ExchangeRateDto item) => ExecuteWithLoadingAsync(async () => { if (!await Message.ConfirmAsync(L["ExchangeRates:ConfirmDeleteManual", item.FromCurrency, item.ToCurrency])) return; await RateService.DeleteManualAsync(item.Id); await Message.SuccessAsync(L["ExchangeRates:ManualRateDeleted"]); await (_rateGrid?.RefreshDataAsync() ?? Task.CompletedTask); }, $"delete-{item.Id}");
    protected Task OpenProviderAsync() { _editingProviderId = null; _provider = new(); _supportedPairsText = string.Empty; _credentialsJson = string.Empty; _providerOpen = true; return Task.CompletedTask; }
    protected Task EditProviderAsync(ProviderConfigurationDto item) { _editingProviderId = item.Id; _provider = new CreateProviderConfigurationDto { ProviderKey = item.ProviderKey, Name = item.Name, Kind = item.Kind, IsActive = item.IsActive, Priority = item.Priority, BaseUrl = item.BaseUrl, RefreshMinutes = item.RefreshMinutes, MaxRateAgeMinutes = item.MaxRateAgeMinutes, SupportedPairs = item.SupportedPairs }; _supportedPairsText = string.Join(", ", item.SupportedPairs ?? []); _credentialsJson = string.Empty; _providerOpen = true; return Task.CompletedTask; }
    protected Task SaveProviderAsync() => ExecuteWithLoadingAsync(async () => { _provider.SupportedPairs = ParsePairs(_supportedPairsText); _provider.Settings = string.IsNullOrWhiteSpace(_credentialsJson) ? null : _credentialsJson; if (_editingProviderId is { } id) await ProviderService.UpdateAsync(id, new UpdateProviderConfigurationDto { Name = _provider.Name, IsActive = _provider.IsActive, Priority = _provider.Priority, BaseUrl = _provider.BaseUrl, Settings = _provider.Settings, RefreshMinutes = _provider.RefreshMinutes, MaxRateAgeMinutes = _provider.MaxRateAgeMinutes, SupportedPairs = _provider.SupportedPairs }); else await ProviderService.CreateAsync(_provider); _providerOpen = false; await Message.SuccessAsync(L["ExchangeRates:ProviderSaved"]); await (_providerGrid?.RefreshDataAsync() ?? Task.CompletedTask); }, LoadingKeys.SaveProvider);
    protected Task TestProviderAsync(Guid id) => ExecuteWithLoadingAsync(async () => { var result = await ProviderService.TestAsync(id); await ShowProviderResultAsync(result, "ExchangeRates:ProviderTestSucceeded"); await (_providerGrid?.RefreshDataAsync() ?? Task.CompletedTask); }, $"test-{id}");
    protected Task RefreshProviderAsync(Guid id) => ExecuteWithLoadingAsync(async () => { var result = await ProviderService.RefreshAsync(id); await ShowProviderResultAsync(result, "ExchangeRates:ProviderRefreshSucceeded"); await RefreshGridsAsync(); }, $"refresh-{id}");
    protected Task OnProviderKindChangedAsync(ExchangeProviderKind value) { _provider.Kind = value; return Task.CompletedTask; }
    protected Task CloseManualAsync() { _manualOpen = false; return Task.CompletedTask; }
    protected Task OnManualOpenChangedAsync(bool value) { _manualOpen = value; return Task.CompletedTask; }
    protected Task CloseProviderAsync() { _providerOpen = false; return Task.CompletedTask; }
    protected Task OnProviderOpenChangedAsync(bool value) { _providerOpen = value; return Task.CompletedTask; }
    protected static SbColor GetHealthColor(ProviderConfigurationDto item) => item.LastError is not null ? SbColor.Danger : item.LastSuccessAt is not null ? SbColor.Success : SbColor.Muted;
    protected string GetHealthText(ProviderConfigurationDto item) => item.LastError ?? (item.LastSuccessAt is null ? L["Unknown"] : L["Healthy"]);
    private async Task RefreshGridsAsync() { await (_providerGrid?.RefreshDataAsync() ?? Task.CompletedTask); await (_rateGrid?.RefreshDataAsync() ?? Task.CompletedTask); }
    private async Task ShowProviderResultAsync(ProviderOperationResultDto result, string successKey) { if (result.Success) await Message.SuccessAsync(L[successKey, result.ImportedRateCount]); else await Message.ErrorAsync(result.Error ?? L["Unhealthy"]); }
    private static string Normalize(string value) => value.Trim().ToUpperInvariant();
    private static List<string> ParsePairs(string value) =>
        value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => item.ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();
}
