using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class ProjectAiWorkspaceAssignment : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; protected set; }
    public Guid ProjectId { get; protected set; }
    public HelpDeskAiWorkspacePurpose Purpose { get; protected set; }
    public Guid HooshvareId { get; protected set; }
    public string HooshvareName { get; protected set; } = string.Empty;

    protected ProjectAiWorkspaceAssignment()
    {
    }

    public ProjectAiWorkspaceAssignment(
        Guid id,
        Guid projectId,
        HelpDeskAiWorkspacePurpose purpose,
        Guid hooshvareId,
        string hooshvareName,
        Guid? tenantId = null) : base(id)
    {
        TenantId = tenantId;
        ProjectId = projectId;
        Purpose = purpose;
        SetHooshvareReference(hooshvareId, hooshvareName);
    }

    public virtual void SetHooshvareReference(Guid hooshvareId, string hooshvareName)
    {
        if (hooshvareId == Guid.Empty)
        {
            throw new ArgumentException($"{nameof(hooshvareId)} cannot be empty.", nameof(hooshvareId));
        }

        HooshvareId = hooshvareId;
        HooshvareName = Check.NotNullOrWhiteSpace(hooshvareName, nameof(hooshvareName), HelpDeskConsts.MaxProjectNameLength);
    }
}
