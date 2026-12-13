using SufiChain.SufiPlatform.HelpDesk.Projects;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Realtime;

public class TicketingRealtimeAccessChecker : ITicketingRealtimeAccessChecker, ITransientDependency
{
    private readonly ICurrentUser _currentUser;
    private readonly IPermissionChecker _permissionChecker;
    private readonly ITicketRepository _tickets;
    private readonly IHelpDeskProjectAccessChecker _projectAccess;

    public TicketingRealtimeAccessChecker(
        ICurrentUser currentUser,
        IPermissionChecker permissionChecker,
        ITicketRepository tickets,
        IHelpDeskProjectAccessChecker projectAccess)
    {
        _currentUser = currentUser;
        _permissionChecker = permissionChecker;
        _tickets = tickets;
        _projectAccess = projectAccess;
    }

    public virtual async Task<bool> CanSubscribeToTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        if (ticketId == Guid.Empty || !await CanReadTicketsAsync())
        {
            return false;
        }

        var ticket = await _tickets.FindAsync(ticketId, includeDetails: false, cancellationToken: cancellationToken);
        if (ticket == null)
        {
            return false;
        }

        var scope = await _projectAccess.GetScopeAsync(cancellationToken);
        return scope.Allows(ticket.ProjectId, allowUnscoped: false);
    }

    public virtual async Task<bool> CanSubscribeToProjectAsync(Guid? projectId, CancellationToken cancellationToken = default)
    {
        if (!await CanReadTicketsAsync())
        {
            return false;
        }

        var scope = await _projectAccess.GetScopeAsync(cancellationToken);
        return scope.Allows(projectId, allowUnscoped: false);
    }

    protected virtual async Task<bool> CanReadTicketsAsync()
    {
        if (!_currentUser.IsAuthenticated)
        {
            return false;
        }

        return await _permissionChecker.IsGrantedAsync(TicketingPermissions.Tickets.Default);
    }
}
