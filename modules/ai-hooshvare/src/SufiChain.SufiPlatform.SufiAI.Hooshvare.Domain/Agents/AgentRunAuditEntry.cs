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
        Detail = TruncateDetail(detail);
    }

    /// <summary>
    /// A long model reply is a valid turn. The audit column stays at its current max, so the
    /// detail is cut with an ellipsis instead of failing the unit of work that saved the reply.
    /// </summary>
    public static string? TruncateDetail(string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
        {
            return null;
        }

        var trimmed = detail.Trim();
        var max = AgentFoundationsConsts.MaxAuditDetailLength;
        if (trimmed.Length <= max)
        {
            return trimmed;
        }

        const string ellipsis = "…";
        return string.Concat(trimmed.AsSpan(0, max - ellipsis.Length), ellipsis);
    }
}
