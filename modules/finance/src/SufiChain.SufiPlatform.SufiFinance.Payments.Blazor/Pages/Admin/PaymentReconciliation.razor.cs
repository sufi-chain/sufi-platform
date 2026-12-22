using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using SufiChain.SufiPlatform.SufiFinance.Payments.Blazor;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin;

public partial class PaymentReconciliation : SufiFinancePaymentsComponentBase
{
    protected static class LoadingKeys
    {
        public const string Import = "import";
        public const string Run = "run";
    }

    private IPaymentReconciliationAppService AppService => LazyGetRequiredService(ref _service);
    private IPaymentReconciliationAppService? _service;
    private List<PaymentReconciliationGatewayDto> _gateways = [];
    private PaymentReconciliationRunDto? _run;
    private string _gatewayId = string.Empty;
    private string _reportDay = string.Empty;
    private string _csv = string.Empty;

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private bool CanSubmit => Guid.TryParse(_gatewayId, out _) && _reportDay.Length == 10;

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Payments:Reconciliation"];
        _reportDay = PreviousTehranDay();
        _gateways = await AppService.GetGatewaysAsync();
    }

    private Task OnGatewayChanged(string? value)
    {
        _gatewayId = value ?? string.Empty;
        return Task.CompletedTask;
    }

    private async Task OnCsvFileAsync(InputFileChangeEventArgs args)
    {
        await using var stream = args.File.OpenReadStream(2 * 1024 * 1024);
        using var reader = new StreamReader(stream);
        _csv = await reader.ReadToEndAsync();
    }

    private Task ImportAsync() => ExecuteWithLoadingAsync(async () =>
    {
        _run = await AppService.ImportCsvAsync(new ImportPaymentReconciliationDto
        {
            GatewayConfigId = Guid.Parse(_gatewayId),
            ReportDay = _reportDay,
            Csv = _csv
        });
    }, LoadingKeys.Import);

    private Task RunAsync() => ExecuteWithLoadingAsync(async () =>
    {
        _run = await AppService.RunForGatewayAsync(new RunPaymentReconciliationDto
        {
            GatewayConfigId = Guid.Parse(_gatewayId),
            ReportDay = _reportDay
        });
    }, LoadingKeys.Run);

    private static string PreviousTehranDay()
    {
        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tehran");
        }
        catch (TimeZoneNotFoundException)
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById("Iran Standard Time");
        }

        return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone).Date.AddDays(-1).ToString("yyyy-MM-dd");
    }
}
