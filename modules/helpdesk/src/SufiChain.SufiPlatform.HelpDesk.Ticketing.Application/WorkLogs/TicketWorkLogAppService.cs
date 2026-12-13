using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Budgets;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.WorkLogs;

public class TicketWorkLogAppService : SufiApplicationService, ITicketWorkLogAppService
{
    private readonly IRepository<TicketWorkLog, Guid> _logs;
    private readonly ITicketRepository _tickets;
    private readonly IHelpDeskBudgetWorkLogGuard _budgetGuard;

    public TicketWorkLogAppService(
        IRepository<TicketWorkLog, Guid> logs,
        ITicketRepository tickets,
        IHelpDeskBudgetWorkLogGuard budgetGuard)
    {
        _logs = logs;
        _tickets = tickets;
        _budgetGuard = budgetGuard;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketTimeSummaryDto> GetTicketTimeAsync(Guid ticketId)
    {
        var ticket = await RequireTicketAsync(ticketId);
        return await MapSummaryAsync(ticket);
    }

    [Authorize(TicketingPermissions.LogWork)]
    public virtual async Task<TicketWorkLogDto> CreateAsync(Guid ticketId, CreateTicketWorkLogInput input)
    {
        var ticket = await RequireTicketAsync(ticketId);
        var userId = input.UserId is { } requested && requested != Guid.Empty
            ? requested
            : CurrentUser.Id ?? Guid.Empty;
        var log = new TicketWorkLog(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            ticket.Id,
            userId,
            input.WorkDate,
            input.Minutes,
            input.Note);
        if (ticket.ProjectId is { } projectId)
        {
            await _budgetGuard.EnsureAllowedAsync(new HelpDeskWorkLogSnapshot
            {
                Id = log.Id,
                ProjectId = projectId,
                TicketId = ticket.Id,
                UserId = userId,
                Hours = input.Minutes / 60m,
                LoggedAt = log.WorkDate
            });
        }

        await _logs.InsertAsync(log, autoSave: true);
        ticket.SetRemainingEstimateMinutes(TicketTimeTracking.NextRemaining(
            ticket.RemainingEstimateMinutes,
            log.Minutes,
            input.SetRemainingEstimate,
            input.RemainingEstimateMinutes));
        await RollupAsync(ticket, excludedLogId: null);
        return MapLog(log, ticket);
    }

    [Authorize(TicketingPermissions.LogWork)]
    public virtual async Task<TicketWorkLogDto> UpdateAsync(Guid id, UpdateTicketWorkLogInput input)
    {
        var log = await _logs.FindAsync(id) ?? throw new BusinessException(TicketingErrorCodes.WorkLogNotFound);
        var ticket = await RequireTicketAsync(log.TicketId);
        var nextDate = TicketTimeTracking.NormalizeWorkDate(input.WorkDate);
        var nextMinutes = TicketTimeTracking.RequireMinutes(input.Minutes);
        if (ticket.ProjectId is { } projectId)
        {
            await _budgetGuard.EnsureEditAllowedAsync(new HelpDeskWorkLogSnapshot
            {
                Id = log.Id,
                ProjectId = projectId,
                TicketId = ticket.Id,
                UserId = log.UserId,
                Hours = log.Minutes / 60m,
                LoggedAt = log.WorkDate
            }, new HelpDeskWorkLogSnapshot
            {
                Id = log.Id,
                ProjectId = projectId,
                TicketId = ticket.Id,
                UserId = log.UserId,
                Hours = nextMinutes / 60m,
                LoggedAt = nextDate
            });
        }

        log.Revise(nextDate, nextMinutes, input.Note);
        await _logs.UpdateAsync(log, autoSave: true);
        if (input.SetRemainingEstimate)
        {
            ticket.SetRemainingEstimateMinutes(TicketTimeTracking.NextRemaining(
                ticket.RemainingEstimateMinutes,
                log.Minutes,
                setRemaining: true,
                input.RemainingEstimateMinutes));
        }

        await RollupAsync(ticket, excludedLogId: null);
        return MapLog(log, ticket);
    }

    [Authorize(TicketingPermissions.LogWork)]
    public virtual async Task DeleteAsync(Guid id)
    {
        var log = await _logs.FindAsync(id) ?? throw new BusinessException(TicketingErrorCodes.WorkLogNotFound);
        var ticket = await RequireTicketAsync(log.TicketId);
        await _logs.DeleteAsync(log, autoSave: true);
        await RollupAsync(ticket, excludedLogId: log.Id);
    }

    [Authorize(TicketingPermissions.LogWork)]
    public virtual async Task<TicketTimeSummaryDto> SetRemainingEstimateAsync(Guid ticketId, SetRemainingEstimateInput input)
    {
        var ticket = await RequireTicketAsync(ticketId);
        ticket.SetRemainingEstimateMinutes(input.Minutes);
        await _tickets.UpdateAsync(ticket, autoSave: true);
        return await MapSummaryAsync(ticket);
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<TicketTimesheetDto> GetTimesheetAsync(GetTicketTimesheetInput input)
    {
        var userId = input.UserId is { } requested && requested != Guid.Empty
            ? requested
            : (Guid?)null;
        var from = TicketTimeTracking.NormalizeWorkDate(input.From);
        var to = TicketTimeTracking.NormalizeWorkDate(input.To);
        if (to < from || (to - from).TotalDays > TicketingConsts.MaxReportRangeDays)
        {
            throw new BusinessException(TicketingErrorCodes.ReportRangeInvalid);
        }

        if (input.ProjectId is { } projectId)
        {
            await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, projectId);
        }

        var endExclusive = to.AddDays(1);
        var query = await _logs.GetQueryableAsync();
        query = query.Where(log => log.WorkDate >= from && log.WorkDate < endExclusive);
        if (userId is Guid selectedUserId)
        {
            query = query.Where(log => log.UserId == selectedUserId);
        }

        var logs = await AsyncExecuter.ToListAsync(query);
        var ticketIds = logs.Select(log => log.TicketId).Distinct().ToList();
        var tickets = ticketIds.Count == 0
            ? new List<Ticket>()
            : await AsyncExecuter.ToListAsync((await _tickets.GetQueryableAsync()).Where(ticket => ticketIds.Contains(ticket.Id)));
        var visible = await VisibleTicketsAsync(tickets, input.ProjectId);
        var byId = visible.ToDictionary(ticket => ticket.Id);
        var rows = logs
            .Where(log => byId.ContainsKey(log.TicketId))
            .OrderBy(log => log.WorkDate)
            .ThenBy(log => byId[log.TicketId].Number)
            .Select(log => MapLog(log, byId[log.TicketId]))
            .ToList();

        var names = await UserNamesAsync(rows.Select(row => row.UserId));
        var buckets = TicketTimesheetBuckets.Build(rows, names);
        return new TicketTimesheetDto
        {
            UserId = userId ?? Guid.Empty,
            From = from,
            To = to,
            TotalMinutes = buckets.TotalMinutes,
            TicketCount = buckets.TicketCount,
            ByDay = buckets.ByDay,
            ByTicket = buckets.ByTicket,
            ByProject = buckets.ByProject,
            ByUser = buckets.ByUser,
            Rows = rows
        };
    }

    protected virtual async Task<Ticket> RequireTicketAsync(Guid ticketId)
    {
        var ticket = await _tickets.FindAsync(ticketId)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", ticketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId, allowUnscoped: ticket.ProjectId == null);
        return ticket;
    }

    protected virtual async Task RollupAsync(Ticket ticket, Guid? excludedLogId)
    {
        var query = await _logs.GetQueryableAsync();
        var minutes = await AsyncExecuter.ToListAsync(
            query.Where(log => log.TicketId == ticket.Id && (excludedLogId == null || log.Id != excludedLogId))
                .Select(log => log.Minutes));
        ticket.SetTimeSpentMinutes(TicketTimeTracking.Sum(minutes));
        await _tickets.UpdateAsync(ticket, autoSave: true);
    }

    protected virtual async Task<TicketTimeSummaryDto> MapSummaryAsync(Ticket ticket)
    {
        var query = await _logs.GetQueryableAsync();
        var logs = await AsyncExecuter.ToListAsync(query.Where(log => log.TicketId == ticket.Id));
        return new TicketTimeSummaryDto
        {
            TicketId = ticket.Id,
            RemainingEstimateMinutes = ticket.RemainingEstimateMinutes,
            TimeSpentMinutes = ticket.TimeSpentMinutes,
            Logs = logs
                .OrderByDescending(log => log.WorkDate)
                .ThenByDescending(log => log.CreationTime)
                .Select(log => MapLog(log, ticket))
                .ToList()
        };
    }

    protected virtual async Task<List<Ticket>> VisibleTicketsAsync(List<Ticket> tickets, Guid? projectId)
    {
        var scope = await HelpDeskProjectAccessLookup.GetScopeAsync(LazyServiceProvider);
        return tickets.Where(ticket =>
        {
            if (projectId.HasValue && ticket.ProjectId != projectId)
            {
                return false;
            }

            return scope.Allows(ticket.ProjectId, allowUnscoped: ticket.ProjectId == null);
        }).ToList();
    }

    protected virtual async Task<Dictionary<Guid, string>> UserNamesAsync(IEnumerable<Guid> userIds)
    {
        var ids = userIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var users = await LazyServiceProvider.LazyGetRequiredService<IIdentityUserRepository>().GetListByIdsAsync(ids);
        return users.ToDictionary(
            user => user.Id,
            user =>
            {
                var name = $"{user.Name} {user.Surname}".Trim();
                return string.IsNullOrWhiteSpace(name) ? user.UserName : name;
            });
    }

    protected virtual TicketWorkLogDto MapLog(TicketWorkLog log, Ticket ticket) => new()
    {
        Id = log.Id,
        TicketId = log.TicketId,
        TicketNumber = ticket.Number,
        Subject = ticket.Subject,
        ProjectId = ticket.ProjectId,
        UserId = log.UserId,
        WorkDate = log.WorkDate,
        Minutes = log.Minutes,
        Note = log.Note
    };
}
