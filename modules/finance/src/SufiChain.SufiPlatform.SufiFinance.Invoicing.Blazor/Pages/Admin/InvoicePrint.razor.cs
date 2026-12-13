using System.Globalization;
using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiFinance.Invoicing.Blazor;
using SufiChain.SufiPlatform.Settings;
using SufiChain.SufiPlatform.SufiFinance.Settings;
using SufiChain.SufiPlatform.UI.Branding;
using Volo.Abp.Settings;

namespace SufiChain.SufiPlatform.SufiFinance.Invoicing.Pages.Admin;

public partial class InvoicePrint : SufiFinanceInvoicingComponentBase
{
    [Parameter] public Guid InvoiceId { get; set; }

    private IAdminInvoiceAppService AppService => LazyGetRequiredService(ref _appService);
    private IAdminInvoiceAppService? _appService;
    private ISettingProvider Settings => LazyGetRequiredService(ref _settings);
    private ISettingProvider? _settings;
    private IBrandingProvider Branding => LazyGetRequiredService(ref _branding);
    private IBrandingProvider? _branding;

    private bool _ready;
    private bool _enabled;
    private InvoiceDto? _invoice;
    private string _sellerName = string.Empty;
    private TimeZoneInfo _timeZone = TimeZoneInfo.Utc;

    protected string Direction => InvoicePrintDocument.IsRightToLeft(CultureInfo.CurrentUICulture) ? "rtl" : "ltr";

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();
        await ExecuteWithLoadingAsync(LoadAsync, "load");
    }

    private async Task LoadAsync()
    {
        _invoice = null;
        _enabled = InvoicePrintDocument.IsEnabled(
            await Settings.GetOrNullAsync(SufiFinanceSettings.InvoicePrintEnabled));
        _ready = true;
        if (!_enabled || InvoiceId == Guid.Empty)
        {
            return;
        }

        _invoice = await AppService.GetAsync(InvoiceId);
        _sellerName = string.IsNullOrWhiteSpace(CurrentTenant.Name) ? Branding.AppName : CurrentTenant.Name;
        _timeZone = InvoicePrintDocument.ResolveTimeZone(
            await Settings.GetOrNullAsync(TimingSettingNames.TimeZone));
    }
}
