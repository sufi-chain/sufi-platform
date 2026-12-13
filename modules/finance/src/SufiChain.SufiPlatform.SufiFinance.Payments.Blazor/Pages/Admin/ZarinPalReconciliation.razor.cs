using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using SufiChain.SufiPlatform.SufiFinance.Payments.Blazor;
using SufiChain.SufiPlatform.UI.Layout;

namespace SufiChain.SufiPlatform.SufiFinance.Payments.Pages.Admin;

public partial class ZarinPalReconciliation : SufiFinancePaymentsComponentBase
{
    protected static class LoadingKeys
    {
        public const string Import = "import";
        public const string Run = "run";
    }

    private IZarinPalReconciliationAppService AppService => LazyGetRequiredService(ref _service);
    private IZarinPalReconciliationAppService? _service;
    private ZarinPalRecoveryStatusDto? _status;
    private List<ZarinPalReconciliationGatewayDto> _gateways = [];
    private ZarinPalReconciliationRunDto? _run;
    private string _gatewayId = string.Empty;
    private string _reportDay = string.Empty;
    private string _csv = string.Empty;

    [Inject] protected IPageLayout PageLayout { get; set; } = default!;

    private bool CanSubmit => _status?.Enabled == true && Guid.TryParse(_gatewayId, out _) && _reportDay.Length == 10;

    protected override async Task OnInitializedAsync()
    {
        PageLayout.Title = L["Payments:ZarinPalReconciliation"];
        _reportDay = PreviousTehranDay();
        _status = await AppService.GetStatusAsync();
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
        _run = await AppService.ImportCsvAsync(new ImportZarinPalReconciliationDto
        {
            GatewayConfigId = Guid.Parse(_gatewayId),
            ReportDay = _reportDay,
            Csv = _csv
        });
    }, LoadingKeys.Import);

    private Task RunAsync() => ExecuteWithLoadingAsync(async () =>
    {
        _run = await AppService.RunForGatewayAsync(new RunZarinPalReconciliationDto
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
