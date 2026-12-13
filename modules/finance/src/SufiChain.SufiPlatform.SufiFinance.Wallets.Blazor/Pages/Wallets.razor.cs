using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Blazor;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Pages;

public partial class Wallets : SufiFinanceWalletsComponentBase
{
    protected static class LoadingKeys { public const string Load = "load"; }
    private IWalletAppService AppService => LazyGetRequiredService(ref _appService);
    private IWalletAppService? _appService;
    protected SbDataGrid<WalletDto>? _grid;
    protected long _totalCount;
    protected int _pageIndex;
    protected int _pageSize = 20;
    protected string? _filter;
    protected string? _currencyCode;
    protected bool _detailsOpen;
    protected WalletDto? _selected;
    protected TimeZoneInfo _zone = UserTimeZoneDisplay.DefaultZone;
    private ISettingProvider Settings => LazyGetRequiredService(ref _settings);
    private ISettingProvider? _settings;

    protected override async Task OnInitializedAsync()
    {
        _zone = UserTimeZoneDisplay.Resolve(await Settings.GetOrNullAsync(TimingSettingNames.TimeZone));
    }

    protected IEnumerable<WalletEntryDto> FilteredEntries =>
        _selected is null
            ? Enumerable.Empty<WalletEntryDto>()
            : _selected.Entries.OrderByDescending(item => item.OccurredAt);

    protected async Task<SbDataResponse<WalletDto>> LoadAsync(SbDataRequest request)
    {
        var result = await AppService.GetListAsync(new GetWalletsInput
        {
            Filter = request.GetFilterValue("OwnerType", "CurrencyCode") ?? _filter,
            CurrencyCode = string.IsNullOrWhiteSpace(_currencyCode) ? null : _currencyCode.Trim().ToUpperInvariant(),
            Sorting = "CurrencyCode",
            SkipCount = request.PageIndex * request.PageSize,
            MaxResultCount = request.PageSize
        });
        _totalCount = result.TotalCount;
        return new(result.Items, result.TotalCount);
    }

    protected Task RefreshAsync() => ExecuteWithLoadingAsync(() => _grid?.RefreshDataAsync() ?? Task.CompletedTask, LoadingKeys.Load);
    protected Task ApplyFiltersAsync() { _pageIndex = 0; return RefreshAsync(); }
    protected Task OnCurrencyChangedAsync(string? value) { _currencyCode = string.IsNullOrWhiteSpace(value) ? null : value; return Task.CompletedTask; }
    protected string FormatPortalSource(DateTime occurredAt, string? sourceType, string? sourceId, string? detail, string fallbackLabel)
    {
        var parts = new List<string> { SufiFinanceUserTime.Format(occurredAt, _zone) };
        if (TryGetWalletSourceLabel(sourceType) is { Length: > 0 } label)
        {
            parts.Add(label);
        }
        else if (!string.IsNullOrWhiteSpace(detail))
        {
            parts.Add(detail);
        }
        else if (!string.IsNullOrWhiteSpace(fallbackLabel))
        {
            parts.Add(fallbackLabel);
        }

        if (!string.IsNullOrWhiteSpace(sourceId) && !Guid.TryParse(sourceId, out _))
        {
            parts.Add(sourceId);
        }

        return string.Join(" · ", parts);
    }

    protected bool ShowPortalSourceDetail(string? sourceType, string? detail) =>
        !string.IsNullOrWhiteSpace(detail) && TryGetWalletSourceLabel(sourceType) is not null;

    private string? TryGetWalletSourceLabel(string? sourceType)
    {
        if (string.IsNullOrWhiteSpace(sourceType))
        {
            return null;
        }

        var localized = L[$"WalletSourceType:{sourceType}"];
        return localized.ResourceNotFound ? null : localized.Value;
    }
    protected Task OnPageChangedAsync(int value) { _pageIndex = value; return RefreshAsync(); }
    protected Task OnPageSizeChangedAsync(int value) { _pageSize = value; _pageIndex = 0; return RefreshAsync(); }
    protected async Task ShowDetailsAsync(Guid id) { _selected = await AppService.GetAsync(id); _detailsOpen = true; }
    protected Task CloseDetailsAsync() { _detailsOpen = false; return Task.CompletedTask; }
    protected Task OnDetailsOpenChangedAsync(bool value) { _detailsOpen = value; return Task.CompletedTask; }
    protected static SbColor GetWalletStatusColor(WalletStatus status) => status switch { WalletStatus.Active => SbColor.Success, WalletStatus.Suspended => SbColor.Warning, _ => SbColor.Muted };
}
