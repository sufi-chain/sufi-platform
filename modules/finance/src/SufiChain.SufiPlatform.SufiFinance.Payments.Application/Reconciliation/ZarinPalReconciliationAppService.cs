using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiFinance.Payments.Permissions;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiFinance.Payments;

[Authorize(SufiFinancePaymentsPermissions.Reconcile)]
public class ZarinPalReconciliationAppService : SufiApplicationService, IZarinPalReconciliationAppService
{
    private readonly ZarinPalRecoverySettingsReader _settings;
    private readonly ZarinPalRecoveryCoordinator _coordinator;
    private readonly IRepository<ZarinPalReconciliationRun, Guid> _runs;

    public ZarinPalReconciliationAppService(
        ZarinPalRecoverySettingsReader settings,
        ZarinPalRecoveryCoordinator coordinator,
        IRepository<ZarinPalReconciliationRun, Guid> runs)
    {
        _settings = settings;
        _coordinator = coordinator;
        _runs = runs;
    }

    public virtual async Task<ZarinPalRecoveryStatusDto> GetStatusAsync()
    {
        var options = await _settings.GetAsync();
        return new ZarinPalRecoveryStatusDto
        {
            Enabled = options.Enabled,
            MinimumTimeoutMinutes = options.MinimumTimeoutMinutes,
            ReconciliationHour = options.ReconciliationHour
        };
    }

    public virtual async Task<List<ZarinPalReconciliationGatewayDto>> GetGatewaysAsync()
    {
        var gateways = await _coordinator.ListGatewaysAsync();
        return gateways.Select(gateway => new ZarinPalReconciliationGatewayDto
        {
            Id = gateway.Id,
            Name = gateway.Name
        }).ToList();
    }

    public virtual async Task<PagedResultDto<ZarinPalReconciliationRunDto>> GetListAsync(GetZarinPalReconciliationsInput input)
    {
        var query = await _runs.GetQueryableAsync();
        query = query.WhereIf(input.GatewayConfigId.HasValue, run => run.GatewayConfigId == input.GatewayConfigId);
        var total = await AsyncExecuter.CountAsync(query);
        var sorting = input.Sorting.IsNullOrWhiteSpace() ? "ReportDay descending" : input.Sorting!;
        var runs = await AsyncExecuter.ToListAsync(query.OrderBy(sorting).PageBy(input.SkipCount, input.MaxResultCount));
        return new PagedResultDto<ZarinPalReconciliationRunDto>(total, runs.Select(run => Map(run, includeItems: false)).ToList());
    }

    public virtual async Task<ZarinPalReconciliationRunDto> GetAsync(Guid id)
    {
        var query = await _runs.WithDetailsAsync();
        var run = await AsyncExecuter.FirstAsync(query.Where(item => item.Id == id));
        return Map(run, includeItems: true);
    }

    public virtual async Task<ZarinPalReconciliationRunDto> ImportCsvAsync(ImportZarinPalReconciliationDto input)
    {
        var rows = ZarinPalReconciliationCsv.Parse(input.Csv);
        var run = await _coordinator.ReconcileAsync(input.GatewayConfigId, input.ReportDay, rows);
        return Map(run, includeItems: true);
    }

    public virtual async Task<ZarinPalReconciliationRunDto> RunForGatewayAsync(RunZarinPalReconciliationDto input)
    {
        var run = await _coordinator.ReconcileAsync(input.GatewayConfigId, input.ReportDay, uploadedRows: null);
        return Map(run, includeItems: true);
    }

    private static ZarinPalReconciliationRunDto Map(ZarinPalReconciliationRun run, bool includeItems)
    {
        return new ZarinPalReconciliationRunDto
        {
            Id = run.Id,
            GatewayConfigId = run.GatewayConfigId,
            ReportDay = run.ReportDay,
            Status = run.Status,
            Source = run.Source,
            MatchedCount = run.MatchedCount,
            ZarinPalOnlyCount = run.ZarinPalOnlyCount,
            OursOnlyCount = run.OursOnlyCount,
            AmountMismatchCount = run.AmountMismatchCount,
            FailureReason = run.FailureReason,
            HasDifference = run.HasDifference,
            Items = includeItems
                ? run.Items.Select(item => new ZarinPalReconciliationItemDto
                {
                    Bucket = item.Bucket,
                    Authority = item.Authority,
                    ReferenceId = item.ReferenceId,
                    AmountRials = item.AmountRials,
                    OurAmount = item.OurAmount,
                    CurrencyCode = item.CurrencyCode,
                    PaymentRequestId = item.PaymentRequestId,
                    Note = item.Note
                }).ToList()
                : []
        };
    }
}
