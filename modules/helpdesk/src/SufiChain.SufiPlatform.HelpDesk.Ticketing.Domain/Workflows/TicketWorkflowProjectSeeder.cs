namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Copies a tenant template onto a project so new tickets use a project workflow.
/// </summary>
public static class TicketWorkflowProjectSeeder
{
    public static TicketWorkflow CopyForProject(
        TicketWorkflow source,
        Guid? tenantId,
        Guid projectId,
        Func<Guid> nextId,
        bool isDefault = true)
    {
        var copy = new TicketWorkflow(nextId(), tenantId, source.Name, projectId, isDefault, source.TemplateKind);
        var map = new Dictionary<Guid, Guid>();
        foreach (var status in source.Statuses.OrderBy(item => item.SortOrder))
        {
            var id = nextId();
            map[status.Id] = id;
            var clone = new TicketWorkflowStatus(
                id,
                tenantId,
                copy.Id,
                status.Key,
                status.SortOrder,
                status.Color,
                status.IsInitial,
                status.IsFinal,
                status.IsCancelled,
                status.PausesSla,
                status.StopsSla,
                status.ShowOnPortal,
                status.Name.LocalizationKey,
                status.Category);
            clone.Rename(Copy(status.Name), Copy(status.PortalLabel));
            copy.AddStatus(clone);
        }

        foreach (var transition in source.Transitions)
        {
            var clonedTransition = new TicketWorkflowTransition(
                nextId(),
                tenantId,
                copy.Id,
                transition.FromStatusId.HasValue ? map[transition.FromStatusId.Value] : null,
                map[transition.ToStatusId],
                transition.Name,
                transition.RequiredPermission);
            clonedTransition.SetScreen(transition.FormDefinitionId, transition.RequireComment);
            copy.AddTransition(clonedTransition);
        }

        return copy;
    }

    private static TicketWorkflowLocalizedText Copy(TicketWorkflowLocalizedText source) => new()
    {
        LocalizationKey = source.LocalizationKey,
        Fa = source.Fa,
        En = source.En,
        Ar = source.Ar,
        Es = source.Es
    };
}
