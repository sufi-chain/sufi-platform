using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// An admin attachment of one hooshvare to one agent. No code change is required.
/// </summary>
public class AgentHooshvareAddition : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual string AgentKey { get; protected set; } = string.Empty;

    public virtual string HooshvareKey { get; protected set; } = string.Empty;

    protected AgentHooshvareAddition()
    {
    }

    public AgentHooshvareAddition(Guid id, Guid? tenantId, string agentKey, string hooshvareKey)
        : base(id)
    {
        TenantId = tenantId;
        AgentKey = Check.NotNullOrWhiteSpace(agentKey, nameof(agentKey), AgentFoundationsConsts.MaxAgentKeyLength);
        HooshvareKey = Check.NotNullOrWhiteSpace(hooshvareKey, nameof(hooshvareKey), AgentFoundationsConsts.MaxHooshvareKeyLength);
    }
}
