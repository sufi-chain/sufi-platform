using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiFinance;
using SufiChain.SufiPlatform.SufiFinance.Payments;

namespace SufiChain.SufiPlatform.SufiFinance.PaymentTransport.Components;

public partial class SufiPaymentTransport : SufiFinancePaymentTransportComponentBase
{
    protected static class LoadingKeys { public const string Submit = "submit"; }

    [Parameter] public PaymentTransportDto? Transport { get; set; }
    [Parameter] public Guid? PaymentId { get; set; }
    [Parameter] public EventCallback<PaymentDto> TransferSubmitted { get; set; }
    [Inject] protected NavigationManager NavigationManager { get; set; } = default!;
    [Inject] protected IJSRuntime JsRuntime { get; set; } = default!;
    [Inject] protected IPaymentAppService PaymentAppService { get; set; } = default!;

    protected string FormId { get; } = $"payment-form-{Guid.NewGuid():N}";
    protected string _transferReference = string.Empty;
    protected string _receiptNote = string.Empty;
    protected bool _submitted;
    protected bool IsRedirect => string.Equals(Transport?.Type, "Redirect", StringComparison.OrdinalIgnoreCase);
    protected bool IsForm => string.Equals(Transport?.Type, "Form", StringComparison.OrdinalIgnoreCase);
    protected bool IsInstructions => string.Equals(Transport?.Type, ManualPaymentProviderConsts.TransportType, StringComparison.OrdinalIgnoreCase);
    private string? _navigatedUrl;
    private IJSObjectReference? _module;

    protected override void OnAfterRender(bool firstRender)
    {
        if (IsRedirect &&
            !string.IsNullOrWhiteSpace(Transport?.Url) &&
            !string.Equals(_navigatedUrl, Transport.Url, StringComparison.Ordinal))
        {
            _navigatedUrl = Transport.Url;
            NavigationManager.NavigateTo(Transport.Url, forceLoad: true);
        }
    }

    protected virtual async Task SubmitFormAsync()
    {
        _module ??= await JsRuntime.InvokeAsync<IJSObjectReference>(
            "import",
            "./_content/SufiChain.SufiPlatform.SufiFinance.PaymentTransport.Blazor/payments.js");
        await _module.InvokeVoidAsync("submitPaymentForm", FormId);
    }

    protected static string FormatInstructionAmount(string amount, string currency) =>
        decimal.TryParse(amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? SufiFinanceAmountFormat.Format(value, currency)
            : amount + " " + currency;

    protected string? Field(string key)
    {
        if (Transport?.HiddenFields == null)
        {
            return null;
        }

        return Transport.HiddenFields.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;
    }

    protected Task SubmitTransferAsync() => ExecuteWithLoadingAsync(async () =>
    {
        if (!PaymentId.HasValue)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_transferReference))
        {
            await Message.WarnAsync(L["Payments:TransferReferenceRequired"]);
            return;
        }

        var payment = await PaymentAppService.SubmitManualTransferAsync(PaymentId.Value, new SubmitManualTransferDto
        {
            TransferReference = _transferReference.Trim(),
            ReceiptNote = string.IsNullOrWhiteSpace(_receiptNote) ? null : _receiptNote.Trim()
        });
        _submitted = true;
        if (TransferSubmitted.HasDelegate)
        {
            await TransferSubmitted.InvokeAsync(payment);
        }
    }, LoadingKeys.Submit);
}
