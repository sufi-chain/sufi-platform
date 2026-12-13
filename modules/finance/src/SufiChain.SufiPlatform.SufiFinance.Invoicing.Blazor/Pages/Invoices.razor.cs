using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages;

public partial class Invoices : SufiFinanceInvoicingComponentBase
{
    protected static class LoadingKeys { public const string Load = "load"; public const string Pay = "pay"; }
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    private IInvoiceAppService AppService => LazyGetRequiredService(ref _appService);
    private IInvoiceAppService? _appService;
    private IPaymentAppService Payments => LazyGetRequiredService(ref _payments);
    private IPaymentAppService? _payments;
    private ISettingProvider Settings => LazyGetRequiredService(ref _settings);
    private ISettingProvider? _settings;
    protected bool _printEnabled;
    protected TimeZoneInfo _zone = UserTimeZoneDisplay.DefaultZone;
    protected SbDataGrid<InvoiceDto>? _grid;
    protected long _totalCount;
    protected int _pageIndex;
    protected int _pageSize = 20;
    protected string? _filter;
    protected string? _currencyCode;
    protected string _status = string.Empty;
    protected bool _detailsOpen;
    protected bool _payOpen;
    protected bool _continuingManual;
    protected InvoiceDto? _selected;
    protected InvoicePaymentOptionsDto? _paymentOptions;
    protected PaymentDto? _gatewayPayment;
    protected Guid _gatewayId;
    private string _idempotencyKey = Guid.NewGuid().ToString("N");

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _printEnabled = InvoicePrintDocument.IsEnabled(
            await Settings.GetOrNullAsync(SufiFinanceSettings.InvoicePrintEnabled));
        _zone = UserTimeZoneDisplay.Resolve(await Settings.GetOrNullAsync(TimingSettingNames.TimeZone));
    }

    protected Task OpenPrintAsync(Guid id)
    {
        Navigation.NavigateTo($"/panel/portal/finance/invoices/{id}/print");
        return Task.CompletedTask;
    }

    protected async Task<SbDataResponse<InvoiceDto>> LoadAsync(SbDataRequest request)
    {
        var result = await AppService.GetListAsync(new GetInvoicesInput { Filter = request.GetFilterValue("Number", "CurrencyCode") ?? _filter, CurrencyCode = string.IsNullOrWhiteSpace(_currencyCode) ? null : _currencyCode.Trim().ToUpperInvariant(), Status = Enum.TryParse<InvoiceStatus>(request.GetFilterValue("Status") ?? _status, out var status) ? status : null, Sorting = "CreationTime DESC", SkipCount = request.PageIndex * request.PageSize, MaxResultCount = request.PageSize });
        _totalCount = result.TotalCount;
        return new(result.Items, result.TotalCount);
    }
    protected Task RefreshAsync() => ExecuteWithLoadingAsync(() => _grid?.RefreshDataAsync() ?? Task.CompletedTask, LoadingKeys.Load);
    protected Task ApplyFiltersAsync() { _pageIndex = 0; return RefreshAsync(); }
    protected Task OnStatusChangedAsync(string? value) { _status = value ?? string.Empty; return Task.CompletedTask; }
    protected Task OnCurrencyChangedAsync(string? value) { _currencyCode = string.IsNullOrWhiteSpace(value) ? null : value; return Task.CompletedTask; }
    protected Task OnPageChangedAsync(int value) { _pageIndex = value; return RefreshAsync(); }
    protected Task OnPageSizeChangedAsync(int value) { _pageSize = value; _pageIndex = 0; return RefreshAsync(); }
    protected string FormatWhen(DateTime value) => SufiFinanceUserTime.Format(value, _zone);
    protected Task ShowDetailsAsync(Guid id) => ExecuteWithLoadingAsync(async () => { _selected = await AppService.GetAsync(id); _detailsOpen = true; }, LoadingKeys.Load);
    protected Task OpenPayAsync(Guid id) => ExecuteWithLoadingAsync(async () => { _continuingManual = false; _selected = await AppService.GetAsync(id); _paymentOptions = await AppService.GetPaymentOptionsAsync(id); _gatewayId = _paymentOptions.Gateways.FirstOrDefault()?.Id ?? Guid.Empty; _gatewayPayment = null; _idempotencyKey = Guid.NewGuid().ToString("N"); _payOpen = true; }, LoadingKeys.Pay);
    protected Task ContinueManualAsync(InvoiceDto item) => ExecuteWithLoadingAsync(async () =>
    {
        if (!item.PaymentRequestId.HasValue)
        {
            return;
        }

        _selected = item;
        _paymentOptions = null;
        _gatewayPayment = await Payments.GetAsync(item.PaymentRequestId.Value);
        _continuingManual = true;
        _payOpen = true;
    }, LoadingKeys.Pay);
    protected Task CancelManualAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (_gatewayPayment is null)
        {
            return;
        }

        await Payments.CancelManualTransferAsync(_gatewayPayment.Id);
        _payOpen = false;
        _continuingManual = false;
        await Message.SuccessAsync(L["Payments:CancelledByPayer"]);
        await RefreshAsync();
    }, LoadingKeys.Pay);
    protected async Task OnTransferSubmittedAsync(PaymentDto payment)
    {
        _gatewayPayment = payment;
        _payOpen = false;
        _continuingManual = false;
        await Message.SuccessAsync(L["Payments:TransferSubmitted"]);
        await RefreshAsync();
    }
    protected Task PayWithWalletAsync() => ExecuteWithLoadingAsync(async () => { if (_selected is null) return; _selected = await AppService.PayWithWalletAsync(_selected.Id, new PayInvoiceWithWalletDto { IdempotencyKey = _idempotencyKey }); _idempotencyKey = Guid.NewGuid().ToString("N"); _payOpen = false; await Message.SuccessAsync(L["Invoicing:Paid"]); await RefreshAsync(); }, LoadingKeys.Pay);
    protected Task PayWithGatewayAsync() => ExecuteWithLoadingAsync(async () => { if (_selected is null || _gatewayId == Guid.Empty) return; _gatewayPayment = await AppService.PayWithGatewayAsync(_selected.Id, new PayInvoiceWithGatewayDto { GatewayConfigId = _gatewayId, IdempotencyKey = _idempotencyKey, PayerRedirectUri = "/panel/portal/finance/invoices" }); _idempotencyKey = Guid.NewGuid().ToString("N"); }, LoadingKeys.Pay);
    protected Task OnGatewayChangedAsync(Guid value) { _gatewayId = value; return Task.CompletedTask; }
    protected Task CloseDetailsAsync() { _detailsOpen = false; return Task.CompletedTask; }
    protected Task OnDetailsOpenChangedAsync(bool value) { _detailsOpen = value; return Task.CompletedTask; }
    protected Task ClosePayAsync() { _payOpen = false; _continuingManual = false; return Task.CompletedTask; }
    protected Task OnPayOpenChangedAsync(bool value) { _payOpen = value; if (!value) { _continuingManual = false; } return Task.CompletedTask; }
    protected static bool IsPayable(InvoiceStatus status) => status == InvoiceStatus.Pending;
    protected static SbColor GetStatusColor(InvoiceStatus status) => status switch { InvoiceStatus.Paid => SbColor.Success, InvoiceStatus.Cancelled or InvoiceStatus.Expired => SbColor.Danger, InvoiceStatus.Draft => SbColor.Muted, _ => SbColor.Warning };
}
