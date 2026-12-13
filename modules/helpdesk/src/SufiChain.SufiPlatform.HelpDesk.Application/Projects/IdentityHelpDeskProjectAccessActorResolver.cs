using SufiChain.SufiPlatform.HelpDesk.Permissions;
using SufiChain.SufiPlatform.Identity;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public class IdentityHelpDeskProjectAccessActorResolver : IHelpDeskProjectAccessActorResolver, ITransientDependency
{
    private readonly ICurrentUser _currentUser;
    private readonly IIdentityUserRepository _userRepository;
    private readonly IPermissionChecker _permissionChecker;

    public IdentityHelpDeskProjectAccessActorResolver(
        ICurrentUser currentUser,
        IIdentityUserRepository userRepository,
        IPermissionChecker permissionChecker)
    {
        _currentUser = currentUser;
        _userRepository = userRepository;
        _permissionChecker = permissionChecker;
    }

    public virtual async Task<HelpDeskProjectAccessActor> ResolveAsync(CancellationToken cancellationToken = default)
    {
        if (_currentUser.Id == null || _currentUser.IsAuthenticated != true)
        {
            return HelpDeskProjectAccessActor.Anonymous;
        }

        var userId = _currentUser.GetId();
        if (await _permissionChecker.IsGrantedAsync(HelpDeskPermissions.Projects.ViewAll))
        {
            return HelpDeskProjectAccessActor.Administrator(userId);
        }

        var roles = await _userRepository.GetRolesAsync(userId, cancellationToken: cancellationToken);
        var organizationUnits = await _userRepository.GetOrganizationUnitsAsync(userId, cancellationToken: cancellationToken);
        return new HelpDeskProjectAccessActor
        {
            IsAuthenticated = true,
            IsAdministrator = false,
            UserId = userId,
            RoleIds = roles.Select(role => role.Id).ToArray(),
            OrganizationUnitIds = organizationUnits.Select(unit => unit.Id).ToArray()
        };
    }
}
