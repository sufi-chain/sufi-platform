using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Blazor;
using SufiChain.SufiPlatform.SufiFinance.Wallets.Hooshvare;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Wallets.Pages.Admin;

public partial class Wallets : SufiFinanceWalletsComponentBase
{
    protected static class LoadingKeys { public const string Load = "load"; public const string Adjust = "adjust"; }
    private IAdminWalletAppService AppService => LazyGetRequiredService(ref _appService);
    private IAdminWalletAppService? _appService;
    protected SbDataGrid<WalletDto>? _grid;
    protected long _totalCount;
    protected int _pageIndex;
    protected int _pageSize = 20;
    protected string? _filter;
    protected string? _ownerType;
    protected string? _currencyCode;
    protected string _status = string.Empty;
    protected bool _detailsOpen;
    protected bool _adjustmentOpen;
    protected WalletAdjustmentKind _adjustmentKind;
    protected Guid? _targetId;
    protected WalletDto? _selected;
    protected TimeZoneInfo _zone = UserTimeZoneDisplay.DefaultZone;
    private ISettingProvider Settings => LazyGetRequiredService(ref _settings);
    private ISettingProvider? _settings;

    protected override async Task OnInitializedAsync()
    {
        _zone = UserTimeZoneDisplay.Resolve(await Settings.GetOrNullAsync(TimingSettingNames.TimeZone));
    }

    protected string FormatWhen(DateTime value) => SufiFinanceUserTime.Format(value, _zone);
    protected string AdjustmentTitle => _adjustmentKind switch
    {
        WalletAdjustmentKind.Credit => L["Wallets:ManualCredit"],
        WalletAdjustmentKind.Reserve => L["Wallets:Reserve"],
        WalletAdjustmentKind.Settle => L["Wallets:Settle"],
        WalletAdjustmentKind.Release => L["Wallets:Release"],
        WalletAdjustmentKind.Reverse => L["Wallets:Reverse"],
        _ => L["Wallets:ManualDebit"]
    };
    protected ManualWalletAdjustmentDto _adjustment = new();
    protected WalletOperationResultDto? _lastResult;

    protected async Task<SbDataResponse<WalletDto>> LoadAsync(SbDataRequest request)
    {
        var result = await AppService.GetListAsync(new GetWalletsInput
        {
            Filter = request.GetFilterValue("OwnerType", "CurrencyCode") ?? _filter,
            OwnerType = string.IsNullOrWhiteSpace(_ownerType) ? null : _ownerType.Trim(),
            CurrencyCode = string.IsNullOrWhiteSpace(_currencyCode) ? null : _currencyCode.Trim().ToUpperInvariant(),
            Status = Enum.TryParse<WalletStatus>(_status, out var status) ? status : null,
            Sorting = "OwnerType, OwnerId, CurrencyCode",
            SkipCount = request.PageIndex * request.PageSize,
            MaxResultCount = request.PageSize
        });
        _totalCount = result.TotalCount;
        return new(result.Items, result.TotalCount);
    }

    protected Task RefreshAsync() => ExecuteWithLoadingAsync(() => _grid?.RefreshDataAsync() ?? Task.CompletedTask, LoadingKeys.Load);
    protected Task ApplyFiltersAsync() { _pageIndex = 0; return RefreshAsync(); }
    protected Task OnStatusChangedAsync(string? value) { _status = value ?? string.Empty; return Task.CompletedTask; }
    protected Task OnCurrencyChangedAsync(string? value) { _currencyCode = string.IsNullOrWhiteSpace(value) ? null : value; return Task.CompletedTask; }
    protected Task OnPageChangedAsync(int value) { _pageIndex = value; return RefreshAsync(); }
    protected Task OnPageSizeChangedAsync(int value) { _pageSize = value; _pageIndex = 0; return RefreshAsync(); }
    protected async Task ShowDetailsAsync(Guid id) { _selected = await AppService.GetAsync(id); _detailsOpen = true; }
    protected Task OpenAdjustmentAsync(WalletDto wallet, bool isCredit) =>
        OpenKindAsync(wallet, isCredit ? WalletAdjustmentKind.Credit : WalletAdjustmentKind.Debit, null, 0);
    protected Task OpenReserveAsync() =>
        _selected is null ? Task.CompletedTask : OpenKindAsync(_selected, WalletAdjustmentKind.Reserve, null, 0);
    protected Task OpenSettleAsync(FundReservationDto reservation) =>
        _selected is null ? Task.CompletedTask : OpenKindAsync(_selected, WalletAdjustmentKind.Settle, reservation.Id, reservation.RemainingAmount);
    protected Task OpenReleaseAsync(Guid reservationId) =>
        _selected is null ? Task.CompletedTask : OpenKindAsync(_selected, WalletAdjustmentKind.Release, reservationId, 0);
    protected Task OpenReverseAsync(Guid entryId) =>
        _selected is null ? Task.CompletedTask : OpenKindAsync(_selected, WalletAdjustmentKind.Reverse, entryId, 0);
    private Task OpenKindAsync(WalletDto wallet, WalletAdjustmentKind kind, Guid? targetId, decimal amount)
    {
        _selected = wallet;
        _adjustmentKind = kind;
        _targetId = targetId;
        _lastResult = null;
        _adjustment = new ManualWalletAdjustmentDto { Amount = amount, IdempotencyKey = Guid.NewGuid().ToString("N") };
        _adjustmentOpen = true;
        return Task.CompletedTask;
    }
    protected Task SaveAdjustmentAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var needsAmount = _adjustmentKind is WalletAdjustmentKind.Credit or WalletAdjustmentKind.Debit or WalletAdjustmentKind.Reserve or WalletAdjustmentKind.Settle;
        if (_selected is null || string.IsNullOrWhiteSpace(_adjustment.Reason) || (needsAmount && _adjustment.Amount <= 0))
        {
            await Message.WarnAsync(L["Wallets:InvalidAdjustment"]);
            return;
        }
        _lastResult = _adjustmentKind switch
        {
            WalletAdjustmentKind.Credit => await AppService.CreditAsync(_selected.Id, _adjustment),
            WalletAdjustmentKind.Debit => await AppService.DebitAsync(_selected.Id, _adjustment),
            WalletAdjustmentKind.Reserve => await AppService.ReserveAsync(_selected.Id, _adjustment),
            WalletAdjustmentKind.Settle => await AppService.SettleAsync(_selected.Id, _targetId!.Value, _adjustment),
            WalletAdjustmentKind.Release => await AppService.ReleaseAsync(_selected.Id, _targetId!.Value, _adjustment),
            _ => await AppService.ReverseAsync(_selected.Id, _targetId!.Value, _adjustment)
        };
        _selected = await AppService.GetAsync(_selected.Id);
        _adjustmentOpen = false;
        await Message.SuccessAsync(L["Wallets:AdjustmentSaved"]);
        await RefreshAsync();
    }, LoadingKeys.Adjust);
    protected Task CloseDetailsAsync() { _detailsOpen = false; return Task.CompletedTask; }
    protected Task OnDetailsOpenChangedAsync(bool value) { _detailsOpen = value; return Task.CompletedTask; }
    protected Task CloseAdjustmentAsync() { _adjustmentOpen = false; return Task.CompletedTask; }
    protected Task OnAdjustmentOpenChangedAsync(bool value) { _adjustmentOpen = value; return Task.CompletedTask; }
    protected static SbColor GetWalletStatusColor(WalletStatus status) => status switch { WalletStatus.Active => SbColor.Success, WalletStatus.Suspended => SbColor.Warning, _ => SbColor.Muted };
    protected enum WalletAdjustmentKind { Credit, Debit, Reserve, Settle, Release, Reverse }

    protected virtual IReadOnlyDictionary<string, string> BuildHooshvareContext()
    {
        var context = new Dictionary<string, string>(StringComparer.Ordinal);
        if (_selected != null)
        {
            context[WalletOpsHooshvareKeys.Context.WalletId] = _selected.Id.ToString();
            if (!string.IsNullOrWhiteSpace(_selected.CurrencyCode))
            {
                context[WalletOpsHooshvareKeys.Context.CurrencyCode] = _selected.CurrencyCode;
            }
        }
        else if (!string.IsNullOrWhiteSpace(_currencyCode))
        {
            context[WalletOpsHooshvareKeys.Context.CurrencyCode] = _currencyCode;
        }

        return context;
    }
}
