using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiBlazor.Components.Feedback;
using SufiChain.SufiPlatform.SufiFinance.Payments.Blazor;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Pages;

public partial class PaymentResult : SufiFinancePaymentsComponentBase
{
    protected static class LoadingKeys { public const string Load = "load"; }
    [Inject] protected IPageLayout PageLayout { get; set; } = default!;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;

    [SupplyParameterFromQuery(Name = SufiFinancePaymentsConsts.ResultTrackingQueryParameter)]
    public string? Tracking { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        PageLayout.Title = L["Payments:Result"];
        if (long.TryParse(Tracking, NumberStyles.None, CultureInfo.InvariantCulture, out var trackingNumber) &&
            trackingNumber > 0)
        {
            _trackingNumberText = trackingNumber.ToString(CultureInfo.InvariantCulture);
            await RefreshAsync();
        }
    }
    private IPaymentAppService PaymentAppService => LazyGetRequiredService(ref _paymentAppService);
    private IPaymentAppService? _paymentAppService;
    protected string? _trackingNumberText;
    protected PaymentDto? _payment;

    protected virtual Task RefreshAsync()
    {
        return ExecuteWithLoadingAsync(async () =>
        {
            if (!long.TryParse(_trackingNumberText, out var trackingNumber))
            {
                await Message.WarnAsync(L["Payments:InvalidTrackingNumber"]);
                return;
            }
            _payment = await PaymentAppService.GetByTrackingNumberAsync(trackingNumber);
        }, LoadingKeys.Load);
    }

    protected virtual string DescribeFailure(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            return string.Empty;
        }

        var localized = L[reason];
        return localized.ResourceNotFound ? reason : localized.Value;
    }

    protected virtual Task OpenInvoicesAsync()
    {
        Navigation.NavigateTo("/panel/portal/finance/invoices");
        return Task.CompletedTask;
    }

    protected static SbAlertSeverity GetSeverity(PaymentStatus status) => status switch
    {
        PaymentStatus.Completed or PaymentStatus.Refunded => SbAlertSeverity.Success,
        PaymentStatus.Failed or PaymentStatus.Expired => SbAlertSeverity.Danger,
        _ => SbAlertSeverity.Info
    };
}
