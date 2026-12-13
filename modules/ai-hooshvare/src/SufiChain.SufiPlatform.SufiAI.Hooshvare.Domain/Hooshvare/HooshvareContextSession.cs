using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

public class HooshvareContextSession : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }
    public virtual Guid HooshvareId { get; protected set; }
    public virtual Guid WorkspaceId { get; protected set; }
    public virtual string WorkspaceName { get; protected set; } = string.Empty;
    public virtual string? Model { get; protected set; }
    public virtual int MaxContextTokens { get; protected set; }
    public virtual string? CurrentSummary { get; protected set; }
    public virtual int SummaryVersion { get; protected set; }

    protected HooshvareContextSession()
    {
    }

    public HooshvareContextSession(
        Guid id,
        Guid? tenantId,
        Guid hooshvareId,
        Guid workspaceId,
        string workspaceName,
        string? model,
        int maxContextTokens)
        : base(id)
    {
        TenantId = tenantId;
        HooshvareId = hooshvareId;
        WorkspaceId = workspaceId;
        WorkspaceName = workspaceName;
        SetActiveRoute(model, maxContextTokens);
    }

    public virtual void UpdateWorkspace(Guid workspaceId, string workspaceName, string? model, int maxContextTokens)
    {
        WorkspaceId = workspaceId;
        WorkspaceName = workspaceName;
        SetActiveRoute(model, maxContextTokens);
    }

    public virtual void SetActiveRoute(string? model, int maxContextTokens)
    {
        Model = model;
        MaxContextTokens = maxContextTokens > 0
            ? maxContextTokens
            : 200000;
    }

    public virtual void SetSummary(string? summary)
    {
        CurrentSummary = string.IsNullOrWhiteSpace(summary) ? null : summary;
        SummaryVersion++;
    }

    public virtual void Clear()
    {
        CurrentSummary = null;
        SummaryVersion = 0;
    }
}
