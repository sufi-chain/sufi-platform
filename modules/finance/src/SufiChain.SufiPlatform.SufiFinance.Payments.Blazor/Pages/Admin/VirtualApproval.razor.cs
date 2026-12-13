using SufiChain.SufiBlazor.Components.Feedback;
using SufiChain.SufiPlatform.SufiFinance.Payments.Blazor;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin;

public partial class VirtualApproval : SufiFinancePaymentsComponentBase
{
    protected static class LoadingKeys
    {
        public const string Decide = "decide";
    }

    private IAdminPaymentAppService AppService => LazyGetRequiredService(ref _appService);
    private IAdminPaymentAppService? _appService;
    protected string? _trackingNumberText;
    protected PaymentDto? _payment;

    protected virtual Task ApproveAsync() => DecideAsync(true);
    protected virtual Task RejectAsync() => DecideAsync(false);

    protected virtual Task DecideAsync(bool approve)
    {
        return ExecuteWithLoadingAsync(async () =>
        {
            if (!long.TryParse(_trackingNumberText, out var trackingNumber))
            {
                await Message.WarnAsync(L["Payments:InvalidTrackingNumber"]);
                return;
            }

            _payment = await AppService.DecideVirtualAsync(trackingNumber, approve);
            await Message.SuccessAsync(L[approve ? "Payments:VirtualApproved" : "Payments:VirtualRejected"]);
        }, LoadingKeys.Decide);
    }

    protected static SbAlertSeverity GetSeverity(PaymentStatus status) => status switch
    {
        PaymentStatus.Completed => SbAlertSeverity.Success,
        PaymentStatus.Failed => SbAlertSeverity.Danger,
        _ => SbAlertSeverity.Info
    };
}
