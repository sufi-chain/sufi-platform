using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Dashboard.Dashboard;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.Dashboard.Providers;

/// <summary>HelpDesk ticketing stats: total tickets and a backlog breakdown by workflow status.</summary>
public class HelpDeskModuleStatsProvider : ModuleStatsProviderBase
{
    public override string Module => "HelpDesk";
    public override string DisplayNameKey => "Module:HelpDesk";
    public override string Icon => "ticket";
    public override string RequiredPermission => "SufiHelpDesk.Ticketing.Tickets";
    public override string? RequiredFeature => "SufiHelpDesk.Ticketing";
    public override int Order => 90;

    private static readonly Dictionary<string, string> KnownStatusKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["New"] = "New",
        ["Assigned"] = "Assigned",
        ["InProgress"] = "InProgress",
        ["In progress"] = "InProgress",
        ["WaitingCustomer"] = "WaitingCustomer",
        ["Waiting on customer"] = "WaitingCustomer",
        ["Waiting for customer"] = "WaitingCustomer",
        ["WaitingThirdParty"] = "WaitingThirdParty",
        ["Waiting on third party"] = "WaitingThirdParty",
        ["Waiting for a third party"] = "WaitingThirdParty",
        ["Resolved"] = "Resolved",
        ["Closed"] = "Closed",
        ["Cancelled"] = "Cancelled",
        ["Canceled"] = "Cancelled"
    };

    private readonly ITicketAppService _ticketApp;

    public HelpDeskModuleStatsProvider(IPermissionChecker permissionChecker, IFeatureChecker featureChecker, ITicketAppService ticketApp)
        : base(permissionChecker, featureChecker)
    {
        _ticketApp = ticketApp;
    }

    protected override async Task<ModuleStatsDto> CollectStatsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        var dto = NewModule();

        var total = await TryAsync(cancellationToken, () => _ticketApp.GetListAsync(new GetTicketsInput { MaxResultCount = 1 }));
        if (total != null)
        {
            dto.Metrics.Add(Metric("TotalTickets", "Metric:HelpDesk:TotalTickets", total.TotalCount));
        }

        var page = await TryAsync(cancellationToken, () => _ticketApp.GetListAsync(new GetTicketsInput { MaxResultCount = 200 }));
        if (page != null)
        {
            var byStatus = page.Items
                .GroupBy(StatusSliceKey)
                .Select(g => EnumSlice("Metric:HelpDesk:Status", g.Key, g.Count()))
                .ToList();
            if (byStatus.Count > 0)
            {
                dto.Breakdowns.Add(new BreakdownDto
                {
                    Key = "ByStatus",
                    LabelKey = "Metric:Breakdown",
                    Slices = byStatus
                });
            }
        }

        return dto;
    }

    public override IEnumerable<StatsMetricDto> GetCatalogMetrics()
    {
        yield return CatalogMetric("TotalTickets", "Metric:HelpDesk:TotalTickets", "count", "none", "How many tickets exist?");
    }

    /// <summary>
    /// V13 removed <c>TicketListDto.Status</c>. Seeded workflow names still map to the old
    /// New / In progress / Closed slices. Any other name stays its own slice. A row with no
    /// name uses the status category open, in progress, or done from the workflow flags.
    /// </summary>
    private static string StatusSliceKey(TicketListDto ticket)
    {
        if (KnownStatusKeys.TryGetValue(ticket.WorkflowStatusName?.Trim() ?? string.Empty, out var known))
        {
            return known;
        }

        if (!string.IsNullOrWhiteSpace(ticket.WorkflowStatusName))
        {
            return ticket.WorkflowStatusName.Trim();
        }

        return StatusCategory(ticket);
    }

    /// <summary>Open, in progress, or done. Done is terminal. Waiting and SLA-stopped rows stay in progress.</summary>
    private static string StatusCategory(TicketListDto ticket)
    {
        if (ticket.IsTerminal || ticket.IsFinal || ticket.IsCancelled)
        {
            return "Done";
        }

        if (ticket.IsWaiting || ticket.PausesSla || ticket.StopsSla)
        {
            return "InProgress";
        }

        return "Open";
    }
}
