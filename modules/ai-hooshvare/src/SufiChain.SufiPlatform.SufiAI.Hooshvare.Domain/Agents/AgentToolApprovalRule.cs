using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// One approval rule. Host-minimum rows cannot be removed. Tenant rows are additions.
/// </summary>
public class AgentToolApprovalRule : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public virtual Guid? TenantId { get; protected set; }

    public virtual bool IsHostMinimum { get; protected set; }

    public virtual AgentToolApprovalMatchKind MatchKind { get; protected set; }

    public virtual McpToolEffect? Effect { get; protected set; }

    public virtual string? ToolName { get; protected set; }

    public virtual string? Category { get; protected set; }

    protected AgentToolApprovalRule()
    {
    }

    public AgentToolApprovalRule(
        Guid id,
        Guid? tenantId,
        bool isHostMinimum,
        AgentToolApprovalMatchKind matchKind,
        McpToolEffect? effect,
        string? toolName,
        string? category)
        : base(id)
    {
        TenantId = tenantId;
        IsHostMinimum = isHostMinimum;
        MatchKind = matchKind;
        Effect = effect;
        ToolName = Normalize(toolName, AgentFoundationsConsts.MaxToolNameLength);
        Category = Normalize(category, AgentFoundationsConsts.MaxCategoryLength);
        EnsureMatchIsComplete();
    }

    public virtual bool Matches(AgentToolModel tool)
    {
        return MatchKind switch
        {
            AgentToolApprovalMatchKind.Effect => tool.Effect == Effect,
            AgentToolApprovalMatchKind.ToolName => string.Equals(tool.Name, ToolName, StringComparison.OrdinalIgnoreCase),
            AgentToolApprovalMatchKind.Category =>
                !string.IsNullOrWhiteSpace(tool.Category)
                && string.Equals(tool.Category, Category, StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    public virtual void EnsureCanRemove()
    {
        if (IsHostMinimum)
        {
            throw new BusinessException(AIHooshvareErrorCodes.HostApprovalRuleCannotBeRemoved);
        }
    }

    private void EnsureMatchIsComplete()
    {
        var valid = MatchKind switch
        {
            AgentToolApprovalMatchKind.Effect => Effect.HasValue,
            AgentToolApprovalMatchKind.ToolName => !string.IsNullOrWhiteSpace(ToolName),
            AgentToolApprovalMatchKind.Category => !string.IsNullOrWhiteSpace(Category),
            _ => false
        };

        if (!valid)
        {
            throw new BusinessException(AIHooshvareErrorCodes.InvalidAgentApprovalRule);
        }
    }

    private static string? Normalize(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Check.Length(value.Trim(), nameof(value), maxLength);
    }
}
