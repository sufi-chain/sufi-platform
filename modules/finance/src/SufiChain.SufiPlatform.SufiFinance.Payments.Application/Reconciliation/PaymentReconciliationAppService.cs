using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[Authorize(SufiFinancePaymentsPermissions.Reconcile)]
public class PaymentReconciliationAppService : SufiApplicationService, IPaymentReconciliationAppService
{
    private readonly PaymentReconciliationSettingsReader _settings;
    private readonly PaymentReconciliationCoordinator _coordinator;
    private readonly IRepository<PaymentReconciliationRun, Guid> _runs;

    public PaymentReconciliationAppService(
        PaymentReconciliationSettingsReader settings,
        PaymentReconciliationCoordinator coordinator,
        IRepository<PaymentReconciliationRun, Guid> runs)
    {
        _settings = settings;
        _coordinator = coordinator;
        _runs = runs;
    }

    public virtual async Task<PaymentReconciliationStatusDto> GetStatusAsync()
    {
        var options = await _settings.GetAsync();
        return new PaymentReconciliationStatusDto
        {
            ReconciliationHour = options.Hour
        };
    }

    public virtual async Task<List<PaymentReconciliationGatewayDto>> GetGatewaysAsync()
    {
        var gateways = await _coordinator.ListGatewaysAsync();
        return gateways.Select(gateway => new PaymentReconciliationGatewayDto
        {
            Id = gateway.Id,
            Name = gateway.Name
        }).ToList();
    }

    public virtual async Task<PagedResultDto<PaymentReconciliationRunDto>> GetListAsync(GetPaymentReconciliationsInput input)
    {
        var query = await _runs.GetQueryableAsync();
        query = query.WhereIf(input.GatewayConfigId.HasValue, run => run.GatewayConfigId == input.GatewayConfigId);
        var total = await AsyncExecuter.CountAsync(query);
        var sorting = input.Sorting.IsNullOrWhiteSpace() ? "ReportDay descending" : input.Sorting!;
        var runs = await AsyncExecuter.ToListAsync(query.OrderBy(sorting).PageBy(input.SkipCount, input.MaxResultCount));
        return new PagedResultDto<PaymentReconciliationRunDto>(total, runs.Select(run => Map(run, includeItems: false)).ToList());
    }

    public virtual async Task<PaymentReconciliationRunDto> GetAsync(Guid id)
    {
        var query = await _runs.WithDetailsAsync();
        var run = await AsyncExecuter.FirstAsync(query.Where(item => item.Id == id));
        return Map(run, includeItems: true);
    }

    public virtual async Task<PaymentReconciliationRunDto> ImportCsvAsync(ImportPaymentReconciliationDto input)
    {
        var rows = PaymentReconciliationCsv.Parse(input.Csv);
        var run = await _coordinator.ReconcileAsync(input.GatewayConfigId, input.ReportDay, rows);
        return Map(run, includeItems: true);
    }

    public virtual async Task<PaymentReconciliationRunDto> RunForGatewayAsync(RunPaymentReconciliationDto input)
    {
        var run = await _coordinator.ReconcileAsync(input.GatewayConfigId, input.ReportDay, uploadedRows: null);
        return Map(run, includeItems: true);
    }

    private static PaymentReconciliationRunDto Map(PaymentReconciliationRun run, bool includeItems)
    {
        return new PaymentReconciliationRunDto
        {
            Id = run.Id,
            GatewayConfigId = run.GatewayConfigId,
            ReportDay = run.ReportDay,
            Status = run.Status,
            Source = run.Source,
            MatchedCount = run.MatchedCount,
            ProviderOnlyCount = run.ProviderOnlyCount,
            OursOnlyCount = run.OursOnlyCount,
            AmountMismatchCount = run.AmountMismatchCount,
            FailureReason = run.FailureReason,
            HasDifference = run.HasDifference,
            Items = includeItems
                ? run.Items.Select(item => new PaymentReconciliationItemDto
                {
                    Bucket = item.Bucket,
                    GatewayReference = item.GatewayReference,
                    ReferenceId = item.ReferenceId,
                    ProviderAmount = item.ProviderAmount,
                    OurAmount = item.OurAmount,
                    CurrencyCode = item.CurrencyCode,
                    PaymentRequestId = item.PaymentRequestId,
                    Note = item.Note
                }).ToList()
                : []
        };
    }
}
