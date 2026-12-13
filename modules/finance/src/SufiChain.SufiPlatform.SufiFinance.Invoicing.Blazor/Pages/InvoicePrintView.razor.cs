using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages;

public partial class InvoicePrintView : SufiFinanceInvoicingComponentBase
{
    [Parameter, EditorRequired] public InvoiceDto Invoice { get; set; } = new();
    [Parameter] public string SellerName { get; set; } = string.Empty;
    [Parameter] public string BackHref { get; set; } = string.Empty;
    [Parameter] public TimeZoneInfo TimeZone { get; set; } = TimeZoneInfo.Utc;
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    [Inject] protected IJSRuntime Js { get; set; } = default!;

    protected string Direction => InvoicePrintDocument.IsRightToLeft(CultureInfo.CurrentUICulture) ? "rtl" : "ltr";
    protected string Language => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
    protected InvoicePrintVatLine Vat => InvoicePrintDocument.Vat(Invoice);
    protected string VatEnabledAttribute => Vat.Enabled ? "true" : "false";
    protected string VatPercentAttribute => Vat.Percent.ToString("0.##", CultureInfo.InvariantCulture);
    protected string TaxAttribute => Vat.TaxAmount.ToString("0.00", CultureInfo.InvariantCulture);

    protected string FormatDate(DateTime value) =>
        InvoicePrintDocument.FormatDate(value, CultureInfo.CurrentUICulture, TimeZone);

    protected Task PrintAsync() => Js.InvokeVoidAsync("print").AsTask();

    protected Task BackAsync()
    {
        if (!string.IsNullOrWhiteSpace(BackHref))
        {
            Navigation.NavigateTo(BackHref);
        }

        return Task.CompletedTask;
    }
}
