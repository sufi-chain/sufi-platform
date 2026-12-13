namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Tenant template with the three status categories used by a Scrum or Kanban board.
/// </summary>
public static class ScrumKanbanWorkflowFactory
{
    public const string Name = "Scrum / Kanban";

    public static TicketWorkflow Create(Guid? tenantId, Func<Guid> nextId, Guid? projectId = null, bool isDefault = false)
    {
        var workflow = new TicketWorkflow(nextId(), tenantId, Name, projectId, isDefault, TicketWorkflowTemplateKind.ScrumKanban);
        var toDo = Status(workflow, tenantId, nextId, TicketWorkflowStatusKeys.ToDo, 0, "#2563eb", initial: true, final: false, stops: false, TicketWorkflowStatusCategory.ToDo);
        var inProgress = Status(workflow, tenantId, nextId, TicketWorkflowStatusKeys.InProgress, 1, "#7c3aed", false, false, false, TicketWorkflowStatusCategory.InProgress);
        var done = Status(workflow, tenantId, nextId, TicketWorkflowStatusKeys.Done, 2, "#16a34a", false, true, true, TicketWorkflowStatusCategory.Done);

        void Link(TicketWorkflowStatus from, TicketWorkflowStatus to, string transitionName) =>
            workflow.AddTransition(new TicketWorkflowTransition(
                nextId(),
                tenantId,
                workflow.Id,
                from.Id,
                to.Id,
                transitionName,
                requiredPermission: null));

        Link(toDo, inProgress, "Start");
        Link(inProgress, done, "Complete");
        Link(done, inProgress, "Reopen");
        Link(inProgress, toDo, "Return");
        return workflow;
    }

    private static TicketWorkflowStatus Status(
        TicketWorkflow workflow,
        Guid? tenantId,
        Func<Guid> nextId,
        string key,
        int sortOrder,
        string color,
        bool initial,
        bool final,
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
            isCancelled: false,
            pausesSla: false,
            stopsSla: stops,
            showOnPortal: true,
            TicketWorkflowStatusKeys.LocalizationKey(key),
            category);
        workflow.AddStatus(status);
        return status;
    }
}
