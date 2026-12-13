using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public class AgentApprovalRuleProvider : ITransientDependency
{
    private readonly IRepository<AgentToolApprovalRule, Guid> _rules;
    private readonly IRepository<AgentToolGovernanceSettings, Guid> _settings;
    private readonly IDataFilter _dataFilter;

    public AgentApprovalRuleProvider(
        IRepository<AgentToolApprovalRule, Guid> rules,
        IRepository<AgentToolGovernanceSettings, Guid> settings,
        IDataFilter dataFilter)
    {
        _rules = rules;
        _settings = settings;
        _dataFilter = dataFilter;
    }

    public virtual async Task<AgentToolApprovalList> GetEffectiveListAsync()
    {
        var stored = await _rules.GetListAsync(rule => !rule.IsHostMinimum);
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var hostExtras = await _rules.GetListAsync(rule => rule.IsHostMinimum && rule.TenantId == null);
            stored.AddRange(hostExtras);
        }

        return Compose(stored);
    }

    public virtual async Task<int?> GetMaxDistinctToolCallsAsync()
    {
        var settings = await _settings.FirstOrDefaultAsync();
        return settings?.MaxDistinctToolCalls;
    }

    public static AgentToolApprovalList Compose(IEnumerable<AgentToolApprovalRule> stored)
    {
        var list = AgentToolApprovalList.WithHostMinimum();
        foreach (var rule in stored)
        {
            list.Add(rule);
        }

        return list;
    }
}
