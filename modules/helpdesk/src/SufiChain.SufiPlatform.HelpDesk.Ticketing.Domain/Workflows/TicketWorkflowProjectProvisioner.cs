using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Ensures each project has its own default workflow, copied from the tenant template.
/// </summary>
public static class TicketWorkflowProjectProvisioner
{
    public static async Task<TicketWorkflow> EnsureDefaultAsync(
        ITicketWorkflowRepository workflows,
        Guid? tenantId,
        Guid projectId,
        Func<Guid> nextId,
        CancellationToken cancellationToken = default)
    {
        var existing = await workflows.FindDefaultForProjectAsync(projectId, cancellationToken);
        if (existing != null)
        {
            return existing;
        }

        var template = await workflows.FindDefaultTemplateAsync(cancellationToken);
        if (template == null)
        {
            template = DefaultServiceWorkflowFactory.Create(tenantId, nextId);
            await workflows.InsertAsync(template, autoSave: true, cancellationToken: cancellationToken);
        }

        var copy = TicketWorkflowProjectSeeder.CopyForProject(template, tenantId, projectId, nextId);
        await workflows.InsertAsync(copy, autoSave: true, cancellationToken: cancellationToken);
        return copy;
    }
}
