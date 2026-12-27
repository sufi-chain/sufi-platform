using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Versions;

public class TicketComponent : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }

    public Guid ProjectId { get; protected set; }

    public string Name { get; protected set; } = string.Empty;

    public string? Description { get; protected set; }

    public Guid? LeadUserId { get; protected set; }

    public bool IsActive { get; protected set; } = true;

    protected TicketComponent()
    {
    }

    public TicketComponent(
        Guid id,
        Guid? tenantId,
        Guid projectId,
        string name,
        string? description,
        Guid? leadUserId)
        : base(id)
    {
        TenantId = tenantId;
        ProjectId = TicketVersion.RequireProject(projectId);
        Rename(name, description);
        SetLead(leadUserId);
        IsActive = true;
    }

    public virtual void Rename(string name, string? description)
    {
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), TicketingConsts.MaxComponentNameLength).Trim();
        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : Check.Length(description.Trim(), nameof(description), TicketingConsts.MaxComponentDescriptionLength);
    }

    public virtual void SetLead(Guid? leadUserId) =>
        LeadUserId = leadUserId is null || leadUserId == Guid.Empty ? null : leadUserId;

    public virtual void SetActive(bool active) => IsActive = active;
}
