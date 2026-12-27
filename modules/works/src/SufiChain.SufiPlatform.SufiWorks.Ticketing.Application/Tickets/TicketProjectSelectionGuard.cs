using SufiChain.SufiPlatform.SufiWorks.Projects;
using SufiChain.SufiPlatform.SufiWorks.Ticketing;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

/// <summary>
/// Create-ticket project rule: the actor can open the project, and a project is
/// required once that actor can choose an active project.
/// </summary>
public class TicketProjectSelectionGuard : ITransientDependency
{
    private readonly IHelpDeskProjectRepository _projects;
    private readonly IHelpDeskProjectAccessChecker _access;

    public TicketProjectSelectionGuard(
        IHelpDeskProjectRepository projects,
        IHelpDeskProjectAccessChecker access)
    {
        _projects = projects;
        _access = access;
    }

    public virtual async Task EnsureAsync(Guid? projectId, CancellationToken cancellationToken = default)
    {
        var scope = await _access.GetScopeAsync(cancellationToken);
        if (projectId is Guid id && id != Guid.Empty)
        {
            scope.Ensure(id);
            var project = await _projects.FindAsync(id, cancellationToken: cancellationToken);
            if (project == null || !project.IsActive)
            {
                throw new BusinessException(TicketingErrorCodes.IntakeProjectNotFound);
            }

            return;
        }

        var active = await _projects.GetActiveListAsync(cancellationToken);
        if (active.Any(project => scope.Allows(project.Id)))
        {
            throw new BusinessException(TicketingErrorCodes.ProjectRequired);
        }
    }
}

public static class TicketProjectSelection
{
    public static async Task EnsureAsync(IAbpLazyServiceProvider lazy, Guid? projectId, CancellationToken cancellationToken = default)
    {
        var guard = lazy.LazyGetService<TicketProjectSelectionGuard>();
        if (guard != null)
        {
            await guard.EnsureAsync(projectId, cancellationToken);
            return;
        }

        await HelpDeskProjectAccessLookup.EnsureAsync(lazy, projectId, cancellationToken: cancellationToken);
    }
}
