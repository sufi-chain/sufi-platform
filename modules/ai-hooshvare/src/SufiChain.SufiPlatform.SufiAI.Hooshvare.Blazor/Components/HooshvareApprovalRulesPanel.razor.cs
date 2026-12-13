using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Blazor.Components;

public partial class HooshvareApprovalRulesPanel : AIHooshvareComponentBase
{
    private readonly List<AgentToolApprovalRuleDto> _rules = new();
    private string _toolName = string.Empty;
    private bool _loaded;

    [Inject]
    protected IAgentToolApprovalAppService ApprovalRules { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _rules.AddRange(await ApprovalRules.GetListAsync());
            _loaded = true;
        }
        catch (Exception ex)
        {
            await HandleErrorAsync(ex);
        }
    }

    private string Describe(AgentToolApprovalRuleDto rule)
    {
        var name = rule.ToolName ?? rule.Category ?? rule.Effect?.ToString() ?? rule.MatchKind.ToString();
        return rule.IsHostMinimum ? $"{name} — {L["Hooshvare:ApprovalRuleLocked"].Value}" : name;
    }

    private async Task AddAsync()
    {
        if (string.IsNullOrWhiteSpace(_toolName))
        {
            return;
        }

        var created = await ApprovalRules.CreateAsync(new CreateAgentApprovalRuleInput
        {
            MatchKind = AgentToolApprovalMatchKind.ToolName,
            ToolName = _toolName.Trim()
        });
        _rules.Add(created);
        _toolName = string.Empty;
    }

    private async Task RemoveAsync(Guid id)
    {
        await ApprovalRules.DeleteAsync(id);
        _rules.RemoveAll(rule => rule.Id == id);
    }
}
