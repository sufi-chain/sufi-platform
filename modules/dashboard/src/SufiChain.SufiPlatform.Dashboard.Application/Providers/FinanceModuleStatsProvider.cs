using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.SufiFinance.Invoicing;
using SufiChain.SufiPlatform.SufiFinance.Payments;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>Finance stats: invoice and payment totals. Payment counts are best-effort
/// (returned empty when the caller lacks the payments admin permission).</summary>
public class FinanceModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "Finance";
    public override string DisplayNameKey => "Module:Finance";
    public override string Icon => "credit-card";
    public override string RequiredPermission => "SufiFinance.Invoicing.Admin";
    public override string? RequiredFeature => "SufiFinance.Invoicing";
    public override int Order => 120;

    private readonly IAdminInvoiceAppService _invoiceApp;
    private readonly IAdminPaymentAppService _paymentApp;

    public FinanceModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, IAdminInvoiceAppService invoiceApp, IAdminPaymentAppService paymentApp)
        : base(permissionChecker, featureChecker)
    {
        _invoiceApp = invoiceApp;
        _paymentApp = paymentApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var invoices = await TryAsync(cancellationToken, () => _invoiceApp.GetListAsync(new GetInvoicesInput { MaxResultCount = 1 }));
        if (invoices != null)
        {
            dto.Metrics.Add(Metric("TotalInvoices", "Metric:Finance:TotalInvoices", invoices.TotalCount));
        }

        var payments = await TryAsync(cancellationToken, () => _paymentApp.GetListAsync(new GetPaymentsInput { MaxResultCount = 1 }));
        if (payments != null)
        {
            dto.Metrics.Add(Metric("TotalPayments", "Metric:Finance:TotalPayments", payments.TotalCount));
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalInvoices", "Metric:Finance:TotalInvoices", "count", "none", "How many invoices exist?");
        yield return CatalogMetric("TotalPayments", "Metric:Finance:TotalPayments", "count", "none", "How many payments exist?");
    }
}
