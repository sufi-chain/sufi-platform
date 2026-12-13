using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// One applied side effect. A later call with the same key returns the stored result.
/// </summary>
public class AgentRunSideEffect : Entity<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual Guid RunId { get; protected set; }

    public virtual string IdempotencyKey { get; protected set; } = string.Empty;

    public virtual string Result { get; protected set; } = string.Empty;

    protected AgentRunSideEffect()
    {
    }

    public AgentRunSideEffect(Guid id, Guid? tenantId, Guid runId, string idempotencyKey, string result)
        : base(id)
    {
        TenantId = tenantId;
        RunId = runId;
        IdempotencyKey = Check.NotNullOrWhiteSpace(idempotencyKey, nameof(idempotencyKey), AgentFoundationsConsts.MaxIdempotencyKeyLength);
        Result = Check.Length(result ?? string.Empty, nameof(result), AgentFoundationsConsts.MaxStepResultLength) ?? string.Empty;
    }
}
