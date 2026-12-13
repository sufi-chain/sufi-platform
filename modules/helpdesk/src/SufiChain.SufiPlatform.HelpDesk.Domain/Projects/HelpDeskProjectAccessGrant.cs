using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public class HelpDeskProjectAccessGrant : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public HelpDeskProjectAccessPrincipalKind PrincipalKind { get; protected set; }

    public Guid PrincipalId { get; protected set; }

    protected HelpDeskProjectAccessGrant()
    {
    }

    public HelpDeskProjectAccessGrant(
        Guid id,
        Guid projectId,
        HelpDeskProjectAccessPrincipalKind principalKind,
        Guid principalId,
        Guid? tenantId = null) : base(id)
    {
        if (projectId == Guid.Empty)
        {
            throw new ArgumentException($"{nameof(projectId)} cannot be empty.", nameof(projectId));
        }

        if (principalId == Guid.Empty)
        {
            throw new ArgumentException($"{nameof(principalId)} cannot be empty.", nameof(principalId));
        }

        if (!Enum.IsDefined(principalKind))
        {
            throw new ArgumentOutOfRangeException(nameof(principalKind), principalKind, "Principal kind is not supported.");
        }

        TenantId = tenantId;
        ProjectId = projectId;
        PrincipalKind = principalKind;
        PrincipalId = principalId;
    }

    /// <summary>
    /// Makes a revoked grant active again. Creation audit stays on the original row.
    /// </summary>
    public virtual void Restore()
    {
        IsDeleted = false;
        DeleterId = null;
        DeletionTime = null;
    }

    public virtual bool Matches(HelpDeskProjectAccessActor actor)
    {
        if (actor == null || !actor.IsAuthenticated || actor.IsAdministrator)
        {
            return false;
        }

        return PrincipalKind switch
        {
            HelpDeskProjectAccessPrincipalKind.User => actor.UserId == PrincipalId,
            HelpDeskProjectAccessPrincipalKind.Role => actor.RoleIds.Contains(PrincipalId),
            HelpDeskProjectAccessPrincipalKind.OrganizationUnit => actor.OrganizationUnitIds.Contains(PrincipalId),
            _ => false
        };
    }
}
