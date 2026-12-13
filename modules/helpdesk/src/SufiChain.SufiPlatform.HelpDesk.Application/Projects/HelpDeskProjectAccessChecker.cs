using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public interface IHelpDeskProjectAccessChecker
{
    Task<HelpDeskProjectAccessScope> GetScopeAsync(CancellationToken cancellationToken = default);
}

public class HelpDeskProjectAccessChecker : IHelpDeskProjectAccessChecker, ITransientDependency
{
    private readonly IHelpDeskProjectAccessActorResolver _actorResolver;
    private readonly IHelpDeskProjectAccessGrantRepository _grantRepository;

    public HelpDeskProjectAccessChecker(
        IHelpDeskProjectAccessActorResolver actorResolver,
        IHelpDeskProjectAccessGrantRepository grantRepository)
    {
        _actorResolver = actorResolver;
        _grantRepository = grantRepository;
    }

    public virtual async Task<HelpDeskProjectAccessScope> GetScopeAsync(CancellationToken cancellationToken = default)
    {
        var actor = await _actorResolver.ResolveAsync(cancellationToken);
        if (!actor.IsAuthenticated || actor.IsAdministrator)
        {
            return HelpDeskProjectAccessScope.Unrestricted;
        }

        var grants = await _grantRepository.GetListForActorAsync(
            actor.UserId,
            actor.RoleIds,
            actor.OrganizationUnitIds,
            cancellationToken);

        return HelpDeskProjectAccessEvaluator.Evaluate(actor, grants);
    }
}
