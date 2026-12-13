using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
[Authorize(TicketingPermissions.Tickets.Default)]
public class TicketWatcherAppService : SufiApplicationService, ITicketWatcherAppService
{
    private readonly IRepository<TicketWatcher, Guid> _watchers;
    private readonly ITicketRepository _tickets;
    private readonly IIdentityUserRepository _users;

    public TicketWatcherAppService(
        IRepository<TicketWatcher, Guid> watchers,
        ITicketRepository tickets,
        IIdentityUserRepository users)
    {
        _watchers = watchers;
        _tickets = tickets;
        _users = users;
    }

    public virtual async Task<List<TicketWatcherDto>> GetListAsync(Guid ticketId)
    {
        await EnsureTicketAsync(ticketId);
        return await MapAsync(ticketId);
    }

    public virtual Task<List<TicketWatcherDto>> WatchAsync(Guid ticketId) =>
        AddAsync(ticketId, CurrentUser.GetId(), requireUpdate: false);

    public virtual async Task<List<TicketWatcherDto>> UnwatchAsync(Guid ticketId)
    {
        await EnsureTicketAsync(ticketId);
        var userId = CurrentUser.GetId();
        var existing = await _watchers.FirstOrDefaultAsync(watcher => watcher.TicketId == ticketId && watcher.UserId == userId);
        if (existing != null)
        {
            await _watchers.DeleteAsync(existing, autoSave: true);
        }

        return await MapAsync(ticketId);
    }

    [Authorize(TicketingPermissions.Tickets.Update)]
    public virtual Task<List<TicketWatcherDto>> AddAsync(Guid ticketId, Guid userId) =>
        AddAsync(ticketId, userId, requireUpdate: true);

    [Authorize(TicketingPermissions.Tickets.Update)]
    public virtual async Task<List<TicketWatcherDto>> RemoveAsync(Guid ticketId, Guid userId)
    {
        await EnsureTicketAsync(ticketId);
        var existing = await _watchers.FirstOrDefaultAsync(watcher => watcher.TicketId == ticketId && watcher.UserId == userId);
        if (existing != null)
        {
            await _watchers.DeleteAsync(existing, autoSave: true);
        }

        return await MapAsync(ticketId);
    }

    protected virtual async Task<List<TicketWatcherDto>> AddAsync(Guid ticketId, Guid userId, bool requireUpdate)
    {
        await EnsureTicketAsync(ticketId);
        if (userId == Guid.Empty)
        {
            throw new BusinessException(TicketingErrorCodes.AssigneeNotEligible);
        }

        if (requireUpdate)
        {
            var user = await _users.FindAsync(userId)
                ?? throw new BusinessException(TicketingErrorCodes.AssigneeNotEligible).WithData("UserId", userId);
            if (!user.IsActive)
            {
                throw new BusinessException(TicketingErrorCodes.AssigneeNotEligible).WithData("UserId", userId);
            }
        }

        var existing = await _watchers.FirstOrDefaultAsync(watcher => watcher.TicketId == ticketId && watcher.UserId == userId);
        if (existing == null)
        {
            await _watchers.InsertAsync(new TicketWatcher(GuidGenerator.Create(), CurrentTenant.Id, ticketId, userId), autoSave: true);
        }

        return await MapAsync(ticketId);
    }

    private async Task EnsureTicketAsync(Guid ticketId)
    {
        var ticket = await _tickets.FindAsync(ticketId)
            ?? throw new BusinessException(TicketingErrorCodes.TicketNotFound).WithData("TicketId", ticketId);
        await HelpDeskProjectAccessLookup.EnsureAsync(LazyServiceProvider, ticket.ProjectId);
    }

    private async Task<List<TicketWatcherDto>> MapAsync(Guid ticketId)
    {
        var rows = await _watchers.GetListAsync(watcher => watcher.TicketId == ticketId);
        var ids = rows.Select(row => row.UserId).Distinct().ToList();
        var users = ids.Count == 0 ? [] : await _users.GetListByIdsAsync(ids);
        var names = users.ToDictionary(user => user.Id, user => Format(user));
        var current = CurrentUser.Id;
        return rows
            .Select(row => new TicketWatcherDto
            {
                UserId = row.UserId,
                DisplayName = names.TryGetValue(row.UserId, out var name) ? name : row.UserId.ToString("N")[..8],
                IsCurrentUser = row.UserId == current
            })
            .OrderBy(row => row.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static string Format(IdentityUser user) =>
        string.IsNullOrWhiteSpace(user.UserName) ? user.Id.ToString("N")[..8] : user.UserName;
}
