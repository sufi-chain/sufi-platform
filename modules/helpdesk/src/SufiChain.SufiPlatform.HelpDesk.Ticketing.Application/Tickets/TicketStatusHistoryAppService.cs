using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
public class TicketStatusHistoryAppService : SufiApplicationService, ITicketStatusHistoryAppService
{
    public const int MaxPageSize = 50;

    private readonly ITicketRepository _tickets;
    private readonly IRepository<TicketStatusHistory, Guid> _history;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly IIdentityUserRepository _users;

    public TicketStatusHistoryAppService(
        ITicketRepository tickets,
        IRepository<TicketStatusHistory, Guid> history,
        ITicketWorkflowRepository workflows,
        IIdentityUserRepository users)
    {
        _tickets = tickets;
        _history = history;
        _workflows = workflows;
        _users = users;
    }

    [Authorize(TicketingPermissions.Tickets.Default)]
    public virtual async Task<PagedResultDto<TicketStatusHistoryItemDto>> GetListAsync(
        GetTicketStatusHistoryInput input,
        CancellationToken cancellationToken = default)
    {
        var ticket = await _tickets.FindAsync(input.TicketId, includeDetails: false, cancellationToken: cancellationToken)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", input.TicketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId, cancellationToken: cancellationToken);

        var pageSize = input.MaxResultCount < 1 ? 1 : Math.Min(input.MaxResultCount, MaxPageSize);
        var skip = input.SkipCount < 0 ? 0 : input.SkipCount;
        var query = TicketStatusHistoryQuery.ForTicketNewestFirst(await _history.GetQueryableAsync(), input.TicketId);
        var total = await AsyncExecuter.CountAsync(query, cancellationToken);
        var rows = await AsyncExecuter.ToListAsync(query.Skip(skip).Take(pageSize), cancellationToken);

        var statusIds = rows
            .SelectMany(row => new Guid?[] { row.FromStatusId, row.ToStatusId })
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();
        var statuses = statusIds.Count == 0
            ? new Dictionary<Guid, TicketWorkflowStatus>()
            : (await _workflows.GetStatusesByIdsAsync(statusIds, cancellationToken)).ToDictionary(status => status.Id);

        var userIds = rows.Where(row => row.ByUserId.HasValue).Select(row => row.ByUserId!.Value).Distinct().ToList();
        var users = userIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await _users.GetListByIdsAsync(userIds, includeDetails: false, cancellationToken: cancellationToken))
                .ToDictionary(user => user.Id, DisplayName);

        return new PagedResultDto<TicketStatusHistoryItemDto>(total, rows.Select(row => Map(row, statuses, users)).ToList());
    }

    protected virtual TicketStatusHistoryItemDto Map(
        TicketStatusHistory row,
        IReadOnlyDictionary<Guid, TicketWorkflowStatus> statuses,
        IReadOnlyDictionary<Guid, string> users)
    {
        return new TicketStatusHistoryItemDto
        {
            Id = row.Id,
            TicketId = row.TicketId,
            FromStatusId = row.FromStatusId,
            FromStatusName = NameOf(row.FromStatusId, statuses),
            ToStatusId = row.ToStatusId,
            ToStatusName = NameOf(row.ToStatusId, statuses),
            At = row.At,
            ByUserId = row.ByUserId,
            ByUserName = row.ByUserId is Guid userId && users.TryGetValue(userId, out var name) ? name : string.Empty
        };
    }

    protected virtual string NameOf(Guid? statusId, IReadOnlyDictionary<Guid, TicketWorkflowStatus> statuses)
    {
        if (statusId is not Guid id || !statuses.TryGetValue(id, out var status))
        {
            return string.Empty;
        }

        return status.Name.Resolve(CultureInfo.CurrentUICulture.Name, "en", Localize);
    }

    protected virtual string? Localize(string key)
    {
        try
        {
            return L[key];
        }
        catch (Exception)
        {
            return null;
        }
    }

    protected static string DisplayName(IdentityUser user)
    {
        var name = $"{user.Name} {user.Surname}".Trim();
        return string.IsNullOrWhiteSpace(name) ? user.UserName : name;
    }
}
