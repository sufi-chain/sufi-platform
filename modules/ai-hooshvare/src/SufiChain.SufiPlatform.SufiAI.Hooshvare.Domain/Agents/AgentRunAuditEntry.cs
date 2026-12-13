using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentRunAuditEntry : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid RunId { get; protected set; }

    public virtual DateTime OccurredAt { get; protected set; }

    public virtual string Action { get; protected set; } = string.Empty;

    public virtual string? Detail { get; protected set; }

    protected AgentRunAuditEntry()
    {
    }

    public AgentRunAuditEntry(Guid id, Guid? tenantId, Guid runId, DateTime occurredAt, string action, string? detail)
        : base(id)
    {
        TenantId = tenantId;
        RunId = runId;
        OccurredAt = occurredAt;
        Action = Check.NotNullOrWhiteSpace(action, nameof(action), AgentFoundationsConsts.MaxAuditActionLength);
        Detail = string.IsNullOrWhiteSpace(detail)
            ? null
            : Check.Length(detail.Trim(), nameof(detail), AgentFoundationsConsts.MaxAuditDetailLength);
    }
}
