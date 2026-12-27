using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Routing;

/// <summary>
/// Maps (Project, Category) → Organization Unit (team). Optional <see cref="RequiredRoleId"/>
/// is a skill tiebreaker hint for later phases; MVP picks the first ordered match.
/// </summary>
public class RoutingRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public string Name { get; protected set; } = string.Empty;
    public Guid? ProjectId { get; protected set; }
    public Guid? CategoryId { get; protected set; }
    public Guid OrganizationUnitId { get; protected set; }
    public Guid? RequiredRoleId { get; protected set; }
    public int Order { get; protected set; }
    public bool IsActive { get; protected set; } = true;

    protected RoutingRule()
    {
    }

    public RoutingRule(
        Guid id,
        Guid? tenantId,
        string name,
        Guid organizationUnitId,
        Guid? projectId = null,
        Guid? categoryId = null,
        Guid? requiredRoleId = null,
        int order = 0)
        : base(id)
    {
        TenantId = tenantId;
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxRoutingRuleNameLength);
        OrganizationUnitId = organizationUnitId;
        ProjectId = projectId;
        CategoryId = categoryId;
        RequiredRoleId = requiredRoleId;
        Order = order;
        IsActive = true;
    }

    public virtual void SetName(string name)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxRoutingRuleNameLength);
    }

    public virtual void SetTarget(Guid organizationUnitId, Guid? projectId, Guid? categoryId, Guid? requiredRoleId)
    {
        OrganizationUnitId = organizationUnitId;
        ProjectId = projectId;
        CategoryId = categoryId;
        RequiredRoleId = requiredRoleId;
    }

    public virtual void SetOrder(int order)
    {
        Order = order;
    }

    public virtual void SetActive(bool active)
    {
        IsActive = active;
    }
}
