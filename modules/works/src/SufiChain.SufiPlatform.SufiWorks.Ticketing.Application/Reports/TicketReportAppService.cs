using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Workflows;
using System.Globalization;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Reports;

public class TicketReportAppService : SufiApplicationService, ITicketReportAppService
{
    protected ITicketRepository TicketRepository { get; }

    protected ITicketWorkflowRepository WorkflowRepository { get; }

    protected IRepository<TicketStatusHistory, Guid> StatusHistory { get; }

    public TicketReportAppService(
        ITicketRepository ticketRepository,
        ITicketWorkflowRepository workflowRepository,
        IRepository<TicketStatusHistory, Guid> statusHistory)
    {
        TicketRepository = ticketRepository;
        WorkflowRepository = workflowRepository;
        StatusHistory = statusHistory;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketReportSummaryDto> GetSummaryAsync(Guid? projectId = null)
    {
        if (projectId.HasValue)
        {
            (await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider)).Ensure(projectId.Value);
        }

        var restrict = (await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider)).RestrictToProjectIds;
        var workflows = await WorkflowRepository.GetListWithDetailsAsync();
        if (projectId.HasValue)
        {
            var forProject = workflows.Where(workflow => workflow.ProjectId == projectId).ToList();
            workflows = forProject.Count > 0
                ? forProject
                : workflows.Where(workflow => workflow.ProjectId == null).ToList();
        }

        var byStatus = new List<TicketReportCountDto>();
        long total = 0;
        foreach (var workflow in workflows)
        {
            foreach (var status in workflow.Statuses.OrderBy(item => item.SortOrder))
            {
                var count = await TicketRepository.GetCountByWorkflowStatusAsync(status.Id, restrict);
                total += count;
                byStatus.Add(new TicketReportCountDto
                {
                    Key = status.Id.ToString(),
                    Name = status.Name.Resolve(CultureInfo.CurrentUICulture.Name, "en", key => L[key]),
                    Count = count,
                    IsFinal = status.IsFinal
                });
            }
        }

        var bySla = new List<TicketReportCountDto>();
        foreach (var slaStatus in Enum.GetValues<TicketSlaStatus>())
        {
            var count = await TicketRepository.GetCountByQueueAsync(slaStatus: slaStatus, restrictToProjectIds: restrict);
            bySla.Add(new TicketReportCountDto
            {
                Key = slaStatus.ToString(),
                Count = count
            });
        }

        return new TicketReportSummaryDto
        {
            Total = total,
            ByStatus = byStatus,
            BySlaStatus = bySla
        };
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<CumulativeFlowReportDto> GetCumulativeFlowAsync(GetFlowReportInput input)
    {
        var today = TicketFlowMetrics.UtcDate(Clock.Now);
        var from = input.From.HasValue ? TicketFlowMetrics.UtcDate(input.From.Value) : today.AddDays(-13);
        var to = input.To.HasValue ? TicketFlowMetrics.UtcDate(input.To.Value) : today;
        var (tickets, statuses, history) = await LoadFlowAsync(input.ProjectId);
        var finalStatusIds = statuses.Where(status => status.IsFinal).Select(status => status.Id).ToHashSet();
        var report = TicketFlowMetrics.BuildCumulativeFlow(from, to, tickets, statuses, history);
        return new CumulativeFlowReportDto
        {
            From = report.From,
            To = report.To,
            Statuses = report.Statuses.Select(status => new CumulativeFlowStatusDto
            {
                StatusId = status.StatusId,
                Key = status.Key,
                Name = status.Name,
                SortOrder = status.SortOrder,
                IsFinal = finalStatusIds.Contains(status.StatusId)
            }).ToList(),
            Days = report.Days.Select(day => new CumulativeFlowDayDto
            {
                Date = day.Date,
                Counts = day.Counts.Select(count => new CumulativeFlowCountDto
                {
                    StatusId = count.StatusId,
                    Count = count.Count
                }).ToList()
            }).ToList()
        };
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<CycleTimeReportDto> GetCycleTimeAsync(GetFlowReportInput input)
    {
        var (tickets, statuses, history) = await LoadFlowAsync(input.ProjectId);
        var report = TicketFlowMetrics.BuildCycleTime(tickets, statuses, history);
        var items = report.Items.AsEnumerable();
        if (input.From.HasValue)
        {
            var from = TicketFlowMetrics.UtcDate(input.From.Value);
            items = items.Where(item => item.CompletedAt >= from);
        }

        if (input.To.HasValue)
        {
            var end = TicketFlowMetrics.UtcDate(input.To.Value).AddDays(1);
            items = items.Where(item => item.CompletedAt < end);
        }

        var list = items.ToList();
        int? average = null;
        int? median = null;
        if (list.Count > 0)
        {
            average = (int)Math.Round(list.Average(item => item.Minutes), MidpointRounding.AwayFromZero);
            var ordered = list.Select(item => item.Minutes).OrderBy(value => value).ToList();
            median = ordered.Count % 2 == 1
                ? ordered[ordered.Count / 2]
                : (int)Math.Round((ordered[(ordered.Count / 2) - 1] + ordered[ordered.Count / 2]) / 2d, MidpointRounding.AwayFromZero);
        }

        return new CycleTimeReportDto
        {
            CompletedCount = list.Count,
            AverageMinutes = average,
            MedianMinutes = median,
            Items = list.Select(item => new CycleTimeItemDto
            {
                TicketId = item.TicketId,
                Number = item.Number,
                StartedAt = item.StartedAt,
                CompletedAt = item.CompletedAt,
                Minutes = item.Minutes
            }).ToList()
        };
    }

    protected virtual async Task<(List<FlowTicket> Tickets, List<FlowStatus> Statuses, List<FlowHistory> History)> LoadFlowAsync(Guid? projectId)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        if (projectId.HasValue)
        {
            scope.Ensure(projectId.Value);
        }

        var ticketQuery = await TicketRepository.GetQueryableAsync();
        if (projectId.HasValue)
        {
            ticketQuery = ticketQuery.Where(ticket => ticket.ProjectId == projectId);
        }
        else if (scope.RestrictToProjectIds is { } restricted)
        {
            var ids = restricted.ToList();
            ticketQuery = ticketQuery.Where(ticket => ticket.ProjectId != null && ids.Contains(ticket.ProjectId.Value));
        }

        var tickets = await AsyncExecuter.ToListAsync(ticketQuery);
        var ticketIds = tickets.Select(ticket => ticket.Id).ToList();
        var history = ticketIds.Count == 0
            ? new List<TicketStatusHistory>()
            : await AsyncExecuter.ToListAsync((await StatusHistory.GetQueryableAsync()).Where(row => ticketIds.Contains(row.TicketId)));
        var workflows = await WorkflowRepository.GetListWithDetailsAsync();
        var statuses = workflows
            .SelectMany(workflow => workflow.Statuses)
            .Select(status => new FlowStatus(
                status.Id,
                status.Key,
                status.Name.Resolve(CultureInfo.CurrentUICulture.Name, "en", key => L[key]),
                status.SortOrder,
                status.IsInitial,
                status.IsFinal,
                status.IsCancelled))
            .ToList();

        return (
            tickets.Select(ticket => new FlowTicket(ticket.Id, ticket.Number, ticket.CreationTime)).ToList(),
            statuses,
            history.Select(row => new FlowHistory(row.TicketId, row.ToStatusId, row.At)).ToList());
    }
}
