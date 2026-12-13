using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Features;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Permissions;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

[Authorize(AIHooshvarePermissions.Edit)]
[RequiresFeature(SufiAiHooshvaresFeatures.Enable, SufiAiHooshvaresFeatures.Agents, RequiresAll = true)]
public class AgentToolApprovalAppService : SufiApplicationService, IAgentToolApprovalAppService
{
    private readonly IRepository<AgentToolApprovalRule, Guid> _rules;
    private readonly AgentApprovalRuleProvider _provider;

    public AgentToolApprovalAppService(
        IRepository<AgentToolApprovalRule, Guid> rules,
        AgentApprovalRuleProvider provider)
    {
        _rules = rules;
        _provider = provider;
    }

    public virtual async Task<IReadOnlyList<AgentToolApprovalRuleDto>> GetListAsync()
    {
        var list = await _provider.GetEffectiveListAsync();
        return list.Rules.Select(Map).ToList();
    }

    public virtual async Task<AgentToolApprovalRuleDto> CreateAsync(CreateAgentApprovalRuleInput input)
    {
        var hostMinimum = input.AsHostMinimum && CurrentTenant.Id == null;
        var rule = new AgentToolApprovalRule(
            GuidGenerator.Create(),
            hostMinimum ? null : CurrentTenant.Id,
            hostMinimum,
            input.MatchKind,
            input.Effect,
            input.ToolName,
            input.Category);
        await _rules.InsertAsync(rule, autoSave: true);
        return Map(rule);
    }

    public virtual async Task DeleteAsync(Guid id)
    {
        var rule = await _rules.FindAsync(id) ?? throw new BusinessException(AIHooshvareErrorCodes.ProposalNotFound);
        rule.EnsureCanRemove();
        await _rules.DeleteAsync(rule, autoSave: true);
    }

    private static AgentToolApprovalRuleDto Map(AgentToolApprovalRule rule)
    {
        return new AgentToolApprovalRuleDto
        {
            Id = rule.Id,
            TenantId = rule.TenantId,
            IsHostMinimum = rule.IsHostMinimum,
            MatchKind = rule.MatchKind,
            Effect = rule.Effect,
            ToolName = rule.ToolName,
            Category = rule.Category
        };
    }
}
