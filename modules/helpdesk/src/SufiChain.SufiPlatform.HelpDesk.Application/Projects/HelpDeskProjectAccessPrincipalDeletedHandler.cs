using SufiChain.SufiPlatform.Identity;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

/// <summary>
/// A deleted user, role, or organization unit must not keep a project grant.
/// The delete joins the caller's unit of work.
/// </summary>
public class HelpDeskProjectAccessPrincipalDeletedHandler :
    ILocalEventHandler<EntityDeletedEventData<IdentityUser>>,
    ILocalEventHandler<EntityDeletedEventData<IdentityRole>>,
    ILocalEventHandler<EntityDeletedEventData<OrganizationUnit>>,
    ITransientDependency
{
    private readonly IHelpDeskProjectAccessGrantRepository _grantRepository;

    public HelpDeskProjectAccessPrincipalDeletedHandler(IHelpDeskProjectAccessGrantRepository grantRepository)
    {
        _grantRepository = grantRepository;
    }

    public virtual Task HandleEventAsync(EntityDeletedEventData<IdentityUser> eventData) =>
        RevokeAsync(HelpDeskProjectAccessPrincipalKind.User, eventData.Entity.Id);

    public virtual Task HandleEventAsync(EntityDeletedEventData<IdentityRole> eventData) =>
        RevokeAsync(HelpDeskProjectAccessPrincipalKind.Role, eventData.Entity.Id);

    public virtual Task HandleEventAsync(EntityDeletedEventData<OrganizationUnit> eventData) =>
        RevokeAsync(HelpDeskProjectAccessPrincipalKind.OrganizationUnit, eventData.Entity.Id);

    protected virtual async Task RevokeAsync(HelpDeskProjectAccessPrincipalKind kind, Guid principalId)
    {
        var grants = await _grantRepository.GetListAsync(grant =>
            grant.PrincipalKind == kind && grant.PrincipalId == principalId);
        foreach (var grant in grants)
        {
            await _grantRepository.DeleteAsync(grant, autoSave: false);
        }
    }
}