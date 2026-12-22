using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Per-tenant tool budget. No number is assumed when the row is absent.
/// </summary>
public class AgentToolGovernanceSettings : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual int? MaxDistinctToolCalls { get; protected set; }

    protected AgentToolGovernanceSettings()
    {
    }

    public AgentToolGovernanceSettings(Guid id, Guid? tenantId, int? maxDistinctToolCalls)
        : base(id)
    {
        TenantId = tenantId;
        SetMaxDistinctToolCalls(maxDistinctToolCalls);
    }

    public virtual void SetMaxDistinctToolCalls(int? maxDistinctToolCalls)
    {
        if (maxDistinctToolCalls is < 0)
        {
            throw new Volo.Abp.BusinessException(AIHooshvareErrorCodes.InvalidAgentGovernanceBudget);
        }

        MaxDistinctToolCalls = maxDistinctToolCalls;
    }
}
