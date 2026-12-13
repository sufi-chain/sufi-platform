using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

public class TicketIssueTypeDefaults : ITransientDependency
{
    private readonly ITicketIssueTypeRepository _types;
    private readonly ITicketWorkflowRepository _workflows;
    private readonly IGuidGenerator _guids;
    private readonly ICurrentTenant _currentTenant;

    public TicketIssueTypeDefaults(
        ITicketIssueTypeRepository types,
        ITicketWorkflowRepository workflows,
        IGuidGenerator guids,
        ICurrentTenant currentTenant)
    {
        _types = types;
        _workflows = workflows;
        _guids = guids;
        _currentTenant = currentTenant;
    }

    public virtual async Task EnsureAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var existing = await _types.GetListByProjectAsync(projectId, cancellationToken);
        var keys = existing.Select(item => item.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var workflow = await _workflows.FindDefaultForProjectAsync(projectId, cancellationToken)
            ?? await _workflows.FindDefaultTemplateAsync(cancellationToken);
        foreach (var type in TicketIssueTypeFactory.CreateDefaults(_currentTenant.Id, projectId, _guids.Create, workflow?.Id))
        {
            if (keys.Contains(type.Key))
            {
                continue;
            }

            await _types.InsertAsync(type, autoSave: true, cancellationToken: cancellationToken);
        }
    }
}
