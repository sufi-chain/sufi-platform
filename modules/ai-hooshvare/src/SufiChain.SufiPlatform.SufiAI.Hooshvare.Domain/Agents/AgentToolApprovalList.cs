using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Host-minimum rules plus one tenant's additions. Editing the list changes the next call.
/// </summary>
public class AgentToolApprovalList
{
    private readonly List<AgentToolApprovalRule> _rules = new();

    public IReadOnlyList<AgentToolApprovalRule> Rules => _rules;

    public static AgentToolApprovalList WithHostMinimum()
    {
        var list = new AgentToolApprovalList();
        foreach (var category in AgentToolApprovalCategories.HostMinimum)
        {
            list._rules.Add(new AgentToolApprovalRule(
                Guid.NewGuid(),
                tenantId: null,
                isHostMinimum: true,
                AgentToolApprovalMatchKind.Category,
                effect: null,
                toolName: null,
                category: category));
        }

        return list;
    }

    public virtual void Add(AgentToolApprovalRule rule)
    {
        _rules.Add(rule);
    }

    public virtual AgentToolApprovalRule AddTenantRule(
        Guid id,
        Guid tenantId,
        AgentToolApprovalMatchKind matchKind,
        McpToolEffect? effect,
        string? toolName,
        string? category)
    {
        var rule = new AgentToolApprovalRule(id, tenantId, isHostMinimum: false, matchKind, effect, toolName, category);
        _rules.Add(rule);
        return rule;
    }

    public virtual void Remove(Guid ruleId)
    {
        var rule = _rules.FirstOrDefault(item => item.Id == ruleId);
        if (rule == null)
        {
            return;
        }

        rule.EnsureCanRemove();
        _rules.Remove(rule);
    }

    public virtual bool Matches(AgentToolModel tool)
    {
        return _rules.Any(rule => rule.Matches(tool));
    }
}
