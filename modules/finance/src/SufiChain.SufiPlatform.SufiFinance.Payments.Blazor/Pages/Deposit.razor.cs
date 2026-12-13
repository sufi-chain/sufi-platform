using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiFinance.Payments.Blazor;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Pages;

public partial class Deposit : SufiFinancePaymentsComponentBase
{
    protected static class LoadingKeys
    {
        public const string Gateways = "gateways";
        public const string Create = "create";
    }

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    private IPaymentAppService PaymentAppService => LazyGetRequiredService(ref _paymentAppService);
    private IPaymentAppService? _paymentAppService;
    protected decimal _amount;
    protected string _currencyCode = "IRR";
    protected Guid _gatewayId;
    protected List<GatewayConfigDto> _gateways = [];
    protected bool _gatewaysLoaded;
    protected PaymentDto? _payment;
    private string _idempotencyKey = Guid.NewGuid().ToString("N");

    protected override void OnInitialized()
    {
        PageLayout.Title = L["Payments:Deposit"];
    }

    protected virtual Task OnCurrencyChangedAsync(string? value)
    {
        _currencyCode = value ?? string.Empty;
        return Task.CompletedTask;
    }

    protected virtual Task OnGatewayChangedAsync(Guid gatewayId)
    {
        _gatewayId = gatewayId;
        return Task.CompletedTask;
    }

    protected virtual Task ReloadGatewaysAsync()
    {
        return ExecuteWithLoadingAsync(async () =>
        {
            if (string.IsNullOrWhiteSpace(_currencyCode))
            {
                await Message.WarnAsync(L["Payments:CurrencyRequired"]);
                return;
            }
            _gateways = await PaymentAppService.GetCompatibleGatewaysAsync(_currencyCode.Trim().ToUpperInvariant());
            _gatewayId = _gateways.FirstOrDefault()?.Id ?? Guid.Empty;
            _gatewaysLoaded = true;
        }, LoadingKeys.Gateways);
    }

    protected virtual Task CreatePaymentAsync()
    {
        return ExecuteWithLoadingAsync(async () =>
        {
            if (_amount <= 0 || _gatewayId == Guid.Empty)
            {
                await Message.WarnAsync(L["Payments:InvalidPayment"]);
                return;
            }

            var amountText = _amount.ToString("#,0.################", System.Globalization.CultureInfo.InvariantCulture);
            if (!await Message.ConfirmAsync(L["Payments:ConfirmAmount", amountText, _currencyCode.Trim().ToUpperInvariant()]))
            {
                return;
            }

            _payment = await PaymentAppService.CreateAsync(new CreatePaymentDto
            {
                Amount = _amount,
                CurrencyCode = _currencyCode.Trim().ToUpperInvariant(),
                GatewayConfigId = _gatewayId,
                IdempotencyKey = _idempotencyKey,
                LinkedEntityType = "WalletTopUp",
                PayerRedirectUri = "/panel/portal/finance/payment/result"
            });
            _idempotencyKey = Guid.NewGuid().ToString("N");
        }, LoadingKeys.Create);
    }
}
