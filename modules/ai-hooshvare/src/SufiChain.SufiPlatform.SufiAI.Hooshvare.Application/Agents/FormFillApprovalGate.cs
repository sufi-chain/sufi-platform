using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiForms;
using SufiChain.SufiPlatform.SufiForms.Fill;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

public interface IAgentToolApprovalListSource
{
    Task<AgentToolApprovalList> GetListAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Host-minimum rules until a tenant approval list is stored.
/// <c>forms.submit_form</c> is not a host category, so it pauses only when a tenant rule matches it.
/// </summary>
public class HostMinimumAgentToolApprovalListSource : IAgentToolApprovalListSource, ISingletonDependency
{
    public Task<AgentToolApprovalList> GetListAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(AgentToolApprovalList.WithHostMinimum());
    }
}

public class FormFillApprovalGate : IFormFillApprovalGate, ITransientDependency
{
    private readonly IAgentToolApprovalListSource _lists;

    public FormFillApprovalGate(IAgentToolApprovalListSource lists)
    {
        _lists = lists;
    }

    public virtual async Task<bool> PauseSubmitAsync(bool approved, CancellationToken cancellationToken = default)
    {
        var tool = McpToolClassification.Describe(
            SufiFormsHooshvareKeys.Tools.SubmitForm,
            readOnly: false,
            requiresPermission: true,
            permissionName: SufiFormsPermissions.Records.Create);
        var permissions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            SufiFormsPermissions.Records.Create
        };
        var decision = AgentToolGate.Evaluate(
            AgentAccessLevel.Full,
            tool,
            await _lists.GetListAsync(cancellationToken),
            permissions,
            new HashSet<string>(StringComparer.OrdinalIgnoreCase),
            maxDistinctToolCalls: null,
            approved: approved);
        return decision.Kind == AgentToolDecisionKind.PausedForApproval;
    }
}
