using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IZarinPalReconciliationAppService : IApplicationService
{
    Task<ZarinPalRecoveryStatusDto> GetStatusAsync();
    Task<List<ZarinPalReconciliationGatewayDto>> GetGatewaysAsync();
    Task<PagedResultDto<ZarinPalReconciliationRunDto>> GetListAsync(GetZarinPalReconciliationsInput input);
    Task<ZarinPalReconciliationRunDto> GetAsync(Guid id);
    Task<ZarinPalReconciliationRunDto> ImportCsvAsync(ImportZarinPalReconciliationDto input);
    Task<ZarinPalReconciliationRunDto> RunForGatewayAsync(RunZarinPalReconciliationDto input);
}

public class ZarinPalRecoveryStatusDto
{
    public bool Enabled { get; set; }
    public int MinimumTimeoutMinutes { get; set; }
    public int ReconciliationHour { get; set; }
}

public class ZarinPalReconciliationGatewayDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class GetZarinPalReconciliationsInput : PagedAndSortedResultRequestDto
{
    public Guid? GatewayConfigId { get; set; }
}

public class ImportZarinPalReconciliationDto
{
    public Guid GatewayConfigId { get; set; }
    public string ReportDay { get; set; } = string.Empty;
    public string Csv { get; set; } = string.Empty;
}

public class RunZarinPalReconciliationDto
{
    public Guid GatewayConfigId { get; set; }
    public string ReportDay { get; set; } = string.Empty;
}

public class ZarinPalReconciliationRunDto
{
    public Guid Id { get; set; }
    public Guid GatewayConfigId { get; set; }
    public string ReportDay { get; set; } = string.Empty;
    public ZarinPalReconciliationStatus Status { get; set; }
    public ZarinPalReportSource Source { get; set; }
    public int MatchedCount { get; set; }
    public int ZarinPalOnlyCount { get; set; }
    public int OursOnlyCount { get; set; }
    public int AmountMismatchCount { get; set; }
    public string? FailureReason { get; set; }
    public bool HasDifference { get; set; }
    public List<ZarinPalReconciliationItemDto> Items { get; set; } = [];
}

public class ZarinPalReconciliationItemDto
{
    public ZarinPalReconciliationBucket Bucket { get; set; }
    public string? Authority { get; set; }
    public string? ReferenceId { get; set; }
    public long? AmountRials { get; set; }
    public decimal? OurAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public Guid? PaymentRequestId { get; set; }
    public string? Note { get; set; }
}
