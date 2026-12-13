using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

/// <summary>
/// Binds a published SufiForms definition to a project, an organization unit, a category, or both.
/// </summary>
public class TicketIntakeFormBinding : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public Guid? OrganizationUnitId { get; protected set; }

    public Guid? CategoryId { get; protected set; }

    public Guid FormDefinitionId { get; protected set; }

    public int SortOrder { get; protected set; }

    protected TicketIntakeFormBinding()
    {
    }

    public TicketIntakeFormBinding(
        Guid id,
        Guid projectId,
        Guid? organizationUnitId,
        Guid? categoryId,
        Guid formDefinitionId,
        int sortOrder,
        Guid? tenantId)
        : base(id)
    {
        ProjectId = projectId;
        TenantId = tenantId;
        OrganizationUnitId = organizationUnitId;
        CategoryId = categoryId;
        FormDefinitionId = formDefinitionId;
        SortOrder = sortOrder;
    }

    public virtual void Update(Guid? organizationUnitId, Guid? categoryId, Guid formDefinitionId, int sortOrder)
    {
        OrganizationUnitId = organizationUnitId;
        CategoryId = categoryId;
        FormDefinitionId = formDefinitionId;
        SortOrder = sortOrder;
    }
}
