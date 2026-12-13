using Microsoft.AspNetCore.Identity;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Engines;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Notifications;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

public class TicketMentionNotifier : ITransientDependency
{
    private readonly IIdentityUserRepository _users;
    private readonly ILookupNormalizer _normalizer;
    private readonly IRepository<TicketWatcher, Guid> _watchers;
    private readonly INotificationDispatcher _notifications;
    private readonly IGuidGenerator _guids;
    private readonly ICurrentTenant _tenant;
    private readonly ICurrentUser _currentUser;

    public TicketMentionNotifier(
        IIdentityUserRepository users,
        ILookupNormalizer normalizer,
        IRepository<TicketWatcher, Guid> watchers,
        INotificationDispatcher notifications,
        IGuidGenerator guids,
        ICurrentTenant tenant,
        ICurrentUser currentUser)
    {
        _users = users;
        _normalizer = normalizer;
        _watchers = watchers;
        _notifications = notifications;
        _guids = guids;
        _tenant = tenant;
        _currentUser = currentUser;
    }

    public virtual async Task NotifyAsync(Ticket ticket, string? body, CancellationToken cancellationToken = default)
    {
        var names = TicketMentionParser.Parse(body);
        if (names.Count == 0)
        {
            return;
        }

        var mentioned = new List<Guid>();
        foreach (var name in names)
        {
            var normalized = _normalizer.NormalizeName(name);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                continue;
            }

            var user = await _users.FindByNormalizedUserNameAsync(normalized);
            if (user == null || !user.IsActive || user.Id == _currentUser.Id || mentioned.Contains(user.Id))
            {
                continue;
            }

            mentioned.Add(user.Id);
            var existing = await _watchers.FirstOrDefaultAsync(
                watcher => watcher.TicketId == ticket.Id && watcher.UserId == user.Id,
                cancellationToken: cancellationToken);
            if (existing == null)
            {
                await _watchers.InsertAsync(
                    new TicketWatcher(_guids.Create(), _tenant.Id, ticket.Id, user.Id),
                    autoSave: true,
                    cancellationToken: cancellationToken);
            }
        }

        if (mentioned.Count == 0)
        {
            return;
        }

        await _notifications.DispatchAsync(new TicketNotificationContext
        {
            TicketId = ticket.Id,
            TenantId = ticket.TenantId,
            ProjectId = ticket.ProjectId,
            TicketNumber = ticket.Number,
            EventName = TicketingNotificationEventCatalog.Mentioned,
            Priority = ticket.Priority,
            ActorUserId = _currentUser.Id,
            OrganizationUnitId = ticket.OrganizationUnitId,
            Message = body,
            ExtraRecipientUserIds = mentioned,
            LimitToExtraRecipients = true
        }, cancellationToken);
    }
}
