using SufiChain.SufiPlatform.HelpDesk.Ticketing;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Intake;

/// <summary>
/// Flat project category. A null organization unit means the category is global.
/// </summary>
public class TicketIntakeCategory : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public string DisplayName { get; protected set; } = string.Empty;

    public bool IsActive { get; protected set; } = true;

    public int SortOrder { get; protected set; }

    /// <summary>Null shows the category for every organization unit, and when the OU step is off.</summary>
    public Guid? OrganizationUnitId { get; protected set; }

    protected TicketIntakeCategory()
    {
    }

    public TicketIntakeCategory(
        Guid id,
        Guid projectId,
        string displayName,
        bool isActive,
        int sortOrder,
        Guid? organizationUnitId,
        Guid? tenantId)
        : base(id)
    {
        ProjectId = projectId;
        TenantId = tenantId;
        SetDisplayName(displayName);
        IsActive = isActive;
        SortOrder = sortOrder;
        OrganizationUnitId = organizationUnitId;
    }

    public virtual void Update(string displayName, bool isActive, int sortOrder, Guid? organizationUnitId)
    {
        SetDisplayName(displayName);
        IsActive = isActive;
        SortOrder = sortOrder;
        OrganizationUnitId = organizationUnitId;
    }

    public virtual void SetDisplayName(string displayName)
    {
        DisplayName = Check.NotNullOrWhiteSpace(
            displayName,
            nameof(displayName),
            TicketingConsts.MaxIntakeCategoryNameLength);
    }
}
