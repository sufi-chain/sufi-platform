using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.Currencies;
using SufiChain.SufiPlatform.SufiFinance.Payments.Blazor;
using SufiChain.SufiPlatform.SufiFinance.Payments.Hooshvare;
using SufiChain.SufiPlatform.UI.Blazor.Timing;
using Volo.Abp.Authorization;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin;

public partial class Payments : SufiFinancePaymentsComponentBase
{
    protected static class LoadingKeys { public const string Load = "load"; public const string Refund = "refund"; public const string Decide = "decide"; }
    private IAdminPaymentAppService AppService => LazyGetRequiredService(ref _appService);
    private IAdminPaymentAppService? _appService;
    private ISufiFinanceCurrencyLookupAppService Currencies => LazyGetRequiredService(ref _currencies);
    private ISufiFinanceCurrencyLookupAppService? _currencies;
    private ISettingProvider Settings => LazyGetRequiredService(ref _settings);
    private ISettingProvider? _settings;
    protected TimeZoneInfo _zone = UserTimeZoneDisplay.DefaultZone;
    protected Dictionary<string, int> _precision = new(StringComparer.OrdinalIgnoreCase);
    protected SbDataGrid<PaymentDto>? _grid;
    protected long _totalCount;
    protected int _pageIndex;
    protected int _pageSize = 20;
    protected string? _filter;
    protected string _status = string.Empty;
    protected bool _detailsOpen;
    protected bool _refundOpen;
    protected bool _rejectOpen;
    protected Guid? _rejectPaymentId;
    protected string _rejectReason = string.Empty;
    protected string _refundReason = string.Empty;
    protected PaymentDto? _refundPayment;
    protected PaymentDto? _selected;

    protected override async Task OnInitializedAsync()
    {
        _zone = UserTimeZoneDisplay.Resolve(await Settings.GetOrNullAsync(TimingSettingNames.TimeZone));
        try
        {
            var currencies = await Currencies.GetActiveListAsync();
            foreach (var currency in currencies.Items)
            {
                _precision[currency.Code] = currency.Precision;
            }
        }
        catch (AbpAuthorizationException)
        {
            // The grid still formats with the currency's default precision.
        }
    }

    protected string FormatPaymentAmount(decimal amount, string currencyCode) =>
        SufiFinanceAmountFormat.Format(amount, currencyCode, _precision.TryGetValue(currencyCode, out var precision) ? precision : null);

    protected string FormatWhen(DateTime value) => SufiFinanceUserTime.Format(value, _zone);

    protected virtual async Task<SbDataResponse<PaymentDto>> LoadAsync(SbDataRequest request)
    {
        var result = await AppService.GetListAsync(new GetPaymentsInput { Filter = request.GetFilterValue("Number", "Reference") ?? _filter, Status = Enum.TryParse<PaymentStatus>(request.GetFilterValue("Status") ?? _status, out var status) ? status : null, Sorting = "CreationTime DESC", SkipCount = request.PageIndex * request.PageSize, MaxResultCount = request.PageSize });
        _totalCount = result.TotalCount;
        return new(result.Items, result.TotalCount);
    }
    protected Task RefreshAsync() => ExecuteWithLoadingAsync(() => _grid?.RefreshDataAsync() ?? Task.CompletedTask, LoadingKeys.Load);
    protected Task ApplyFiltersAsync() { _pageIndex = 0; return RefreshAsync(); }
    protected Task OnStatusChangedAsync(string? value) { _status = value ?? string.Empty; return Task.CompletedTask; }
    protected Task OnPageChangedAsync(int value) { _pageIndex = value; return RefreshAsync(); }
    protected Task OnPageSizeChangedAsync(int value) { _pageSize = value; _pageIndex = 0; return RefreshAsync(); }
    protected async Task ShowDetailsAsync(Guid id) { _selected = await AppService.GetAsync(id); _detailsOpen = true; }
    protected Task OpenRefundAsync(PaymentDto payment) { _refundPayment = payment; _refundReason = string.Empty; _refundOpen = true; return Task.CompletedTask; }
    protected Task RefundAsync() => ExecuteWithLoadingAsync(async () => { if (_refundPayment is null || string.IsNullOrWhiteSpace(_refundReason)) { await Message.WarnAsync(L["Payments:RefundReasonRequired"]); return; } _selected = await AppService.RefundAsync(_refundPayment.Id, new RefundPaymentDto { Reason = _refundReason.Trim() }); _refundOpen = false; await Message.SuccessAsync(L["Payments:Refunded"]); await RefreshAsync(); }, LoadingKeys.Refund);
    protected Task DecideManualAsync(Guid id, bool approve) => ExecuteWithLoadingAsync(async () =>
    {
        var payment = await AppService.GetAsync(id);
        var prompt = approve ? "Payments:ConfirmManualDecision" : "Payments:RejectManualDecision";
        if (!await Message.ConfirmAsync(L[prompt, payment.Amount, payment.CurrencyCode, payment.ManualTransferReference ?? "—"]))
        {
            return;
        }

        if (!approve)
        {
            _rejectPaymentId = id;
            _rejectReason = string.Empty;
            _rejectOpen = true;
            return;
        }

        _selected = await AppService.DecideManualAsync(id, true);
        await Message.SuccessAsync(L["Payments:ManualConfirmed"]);
        await RefreshAsync();
    }, LoadingKeys.Decide);
    protected Task SubmitRejectAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var reason = _rejectReason.Trim();
        if (!_rejectPaymentId.HasValue || string.IsNullOrWhiteSpace(reason) || reason.Length > SufiFinancePaymentsConsts.FailureReasonLength)
        {
            await Message.WarnAsync(L[SufiFinancePaymentsErrorCodes.RejectReasonRequired]);
            return;
        }

        _selected = await AppService.DecideManualAsync(_rejectPaymentId.Value, new DecideManualPaymentDto { Approve = false, Reason = reason });
        _rejectOpen = false;
        await Message.SuccessAsync(L["Payments:ManualRejected"]);
        await RefreshAsync();
    }, LoadingKeys.Decide);
    protected Task CloseRejectAsync() { _rejectOpen = false; return Task.CompletedTask; }
    protected Task OnRejectOpenChangedAsync(bool value) { _rejectOpen = value; return Task.CompletedTask; }
    protected Task CloseRefundAsync() { _refundOpen = false; return Task.CompletedTask; }
    protected Task OnRefundOpenChangedAsync(bool value) { _refundOpen = value; return Task.CompletedTask; }
    protected Task CloseDetailsAsync() { _detailsOpen = false; return Task.CompletedTask; }
    protected Task OnDetailsOpenChangedAsync(bool value) { _detailsOpen = value; return Task.CompletedTask; }
    protected static SbColor GetStatusColor(PaymentStatus status) => status switch { PaymentStatus.Completed => SbColor.Success, PaymentStatus.Failed or PaymentStatus.Expired => SbColor.Danger, PaymentStatus.Refunded => SbColor.Info, _ => SbColor.Warning };

    protected string RefundTip(PaymentDto payment) =>
        payment.CanRefund || string.IsNullOrWhiteSpace(payment.RefundUnavailableReason)
            ? L["Payments:Refund"]
            : L[payment.RefundUnavailableReason];

    protected static string PaymentStatusLabel(PaymentDto payment)
    {
        if (payment.Status == PaymentStatus.Failed
            && string.Equals(payment.ProviderKey, ManualPaymentProviderConsts.ProviderKey, StringComparison.OrdinalIgnoreCase)
            && string.Equals(payment.FailureReason, ManualTransferSettings.RejectedByAdmin, StringComparison.Ordinal))
        {
            return "Payments:RejectedByAdmin";
        }

        return $"PaymentStatus:{payment.Status}";
    }

    protected virtual IReadOnlyDictionary<string, string> BuildHooshvareContext()
    {
        var context = new Dictionary<string, string>(StringComparer.Ordinal);
        if (_selected != null)
        {
            context[PaymentOpsHooshvareKeys.Context.PaymentId] = _selected.Id.ToString();
            context[PaymentOpsHooshvareKeys.Context.Status] = _selected.Status.ToString();
        }
        else if (!string.IsNullOrWhiteSpace(_status))
        {
            context[PaymentOpsHooshvareKeys.Context.Status] = _status;
        }

        return context;
    }
}
