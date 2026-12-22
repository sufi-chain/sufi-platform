using SufiChain.SufiPlatform.Application.Dtos;
using Volo.Abp.Application.Services;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

public interface IPaymentReconciliationAppService : IApplicationService
{
    Task<PaymentReconciliationStatusDto> GetStatusAsync();
    Task<List<PaymentReconciliationGatewayDto>> GetGatewaysAsync();
    Task<PagedResultDto<PaymentReconciliationRunDto>> GetListAsync(GetPaymentReconciliationsInput input);
    Task<PaymentReconciliationRunDto> GetAsync(Guid id);
    Task<PaymentReconciliationRunDto> ImportCsvAsync(ImportPaymentReconciliationDto input);
    Task<PaymentReconciliationRunDto> RunForGatewayAsync(RunPaymentReconciliationDto input);
}

public class PaymentReconciliationStatusDto
{
    public int ReconciliationHour { get; set; }
}

public class PaymentReconciliationGatewayDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class GetPaymentReconciliationsInput : PagedAndSortedResultRequestDto
{
    public Guid? GatewayConfigId { get; set; }
}

public class ImportPaymentReconciliationDto
{
    public Guid GatewayConfigId { get; set; }
    public string ReportDay { get; set; } = string.Empty;
    public string Csv { get; set; } = string.Empty;
}

public class RunPaymentReconciliationDto
{
    public Guid GatewayConfigId { get; set; }
    public string ReportDay { get; set; } = string.Empty;
}

public class PaymentReconciliationRunDto
{
    public Guid Id { get; set; }
    public Guid GatewayConfigId { get; set; }
    public string ReportDay { get; set; } = string.Empty;
    public PaymentReconciliationStatus Status { get; set; }
    public PaymentReportSource Source { get; set; }
    public int MatchedCount { get; set; }
    public int ProviderOnlyCount { get; set; }
    public int OursOnlyCount { get; set; }
    public int AmountMismatchCount { get; set; }
    public string? FailureReason { get; set; }
    public bool HasDifference { get; set; }
    public List<PaymentReconciliationItemDto> Items { get; set; } = [];
}

public class PaymentReconciliationItemDto
{
    public PaymentReconciliationBucket Bucket { get; set; }
    public string? GatewayReference { get; set; }
    public string? ReferenceId { get; set; }
    public decimal? ProviderAmount { get; set; }
    public decimal? OurAmount { get; set; }
    public string? CurrencyCode { get; set; }
    public Guid? PaymentRequestId { get; set; }
    public string? Note { get; set; }
}
