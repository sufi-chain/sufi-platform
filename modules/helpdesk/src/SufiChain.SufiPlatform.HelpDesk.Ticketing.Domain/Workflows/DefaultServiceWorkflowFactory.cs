namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Builds the tenant template that reproduces the former eight-value status machine.
/// </summary>
public static class DefaultServiceWorkflowFactory
{
    public static TicketWorkflow Create(Guid? tenantId, Func<Guid> nextId, Guid? projectId = null, bool isDefault = true, string? name = null)
    {
        var workflow = new TicketWorkflow(
            nextId(),
            tenantId,
            name ?? TicketWorkflow.DefaultName,
            projectId,
            isDefault,
            TicketWorkflowTemplateKind.ServiceDesk);
        var statuses = new Dictionary<string, TicketWorkflowStatus>(StringComparer.Ordinal);
        Add(statuses, workflow, tenantId, nextId, TicketWorkflowStatusKeys.New, 0, "#2563eb", true, false, false, false, false, TicketWorkflowStatusCategory.ToDo);
        Add(statuses, workflow, tenantId, nextId, TicketWorkflowStatusKeys.Assigned, 1, "#1d4ed8", false, false, false, false, false, TicketWorkflowStatusCategory.ToDo);
        Add(statuses, workflow, tenantId, nextId, TicketWorkflowStatusKeys.InProgress, 2, "#7c3aed", false, false, false, false, false, TicketWorkflowStatusCategory.InProgress);
        Add(statuses, workflow, tenantId, nextId, TicketWorkflowStatusKeys.WaitingCustomer, 3, "#d97706", false, false, false, true, false, TicketWorkflowStatusCategory.InProgress);
        Add(statuses, workflow, tenantId, nextId, TicketWorkflowStatusKeys.WaitingThirdParty, 4, "#b45309", false, false, false, true, false, TicketWorkflowStatusCategory.InProgress);
        Add(statuses, workflow, tenantId, nextId, TicketWorkflowStatusKeys.Resolved, 5, "#16a34a", false, false, false, false, true, TicketWorkflowStatusCategory.Done);
        Add(statuses, workflow, tenantId, nextId, TicketWorkflowStatusKeys.Closed, 6, "#64748b", false, true, false, false, true, TicketWorkflowStatusCategory.Done);
        Add(statuses, workflow, tenantId, nextId, TicketWorkflowStatusKeys.Cancelled, 7, "#dc2626", false, true, true, false, false, TicketWorkflowStatusCategory.Done);

        void Link(string from, string to, string transitionName) =>
            workflow.AddTransition(new TicketWorkflowTransition(
                nextId(),
                tenantId,
                workflow.Id,
                statuses[from].Id,
                statuses[to].Id,
                transitionName,
                requiredPermission: null));

        Link(TicketWorkflowStatusKeys.New, TicketWorkflowStatusKeys.Assigned, "Assign");
        Link(TicketWorkflowStatusKeys.Assigned, TicketWorkflowStatusKeys.InProgress, "Start");
        Link(TicketWorkflowStatusKeys.InProgress, TicketWorkflowStatusKeys.WaitingCustomer, "WaitForCustomer");
        Link(TicketWorkflowStatusKeys.InProgress, TicketWorkflowStatusKeys.WaitingThirdParty, "WaitForThirdParty");
        Link(TicketWorkflowStatusKeys.WaitingCustomer, TicketWorkflowStatusKeys.InProgress, "Resume");
        Link(TicketWorkflowStatusKeys.WaitingThirdParty, TicketWorkflowStatusKeys.InProgress, "Resume");
        Link(TicketWorkflowStatusKeys.InProgress, TicketWorkflowStatusKeys.Resolved, "Resolve");
        Link(TicketWorkflowStatusKeys.WaitingCustomer, TicketWorkflowStatusKeys.Resolved, "Resolve");
        Link(TicketWorkflowStatusKeys.WaitingThirdParty, TicketWorkflowStatusKeys.Resolved, "Resolve");
        Link(TicketWorkflowStatusKeys.Resolved, TicketWorkflowStatusKeys.InProgress, "Reopen");
        Link(TicketWorkflowStatusKeys.Resolved, TicketWorkflowStatusKeys.Closed, "Close");
        foreach (var from in new[]
                 {
                     TicketWorkflowStatusKeys.New,
                     TicketWorkflowStatusKeys.Assigned,
                     TicketWorkflowStatusKeys.InProgress,
                     TicketWorkflowStatusKeys.WaitingCustomer,
                     TicketWorkflowStatusKeys.WaitingThirdParty,
                     TicketWorkflowStatusKeys.Resolved
                 })
        {
            Link(from, TicketWorkflowStatusKeys.Cancelled, "Cancel");
        }

        return workflow;
    }

    private static void Add(
        Dictionary<string, TicketWorkflowStatus> statuses,
        TicketWorkflow workflow,
        Guid? tenantId,
        Func<Guid> nextId,
        string key,
        int sortOrder,
        string color,
        bool initial,
        bool final,
        bool cancelled,
        bool pauses,
        bool stops,
        TicketWorkflowStatusCategory category)
    {
        var status = new TicketWorkflowStatus(
            nextId(),
            tenantId,
            workflow.Id,
            key,
            sortOrder,
            color,
            initial,
            final,
            cancelled,
            pauses,
            stops,
            showOnPortal: true,
            TicketWorkflowStatusKeys.LocalizationKey(key),
            category);
        statuses[key] = status;
        workflow.AddStatus(status);
    }
}
