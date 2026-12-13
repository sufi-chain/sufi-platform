namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Fills category and template kind on workflows that were stored before those columns existed.
/// </summary>
public static class TicketWorkflowCategoryBackfill
{
    public static bool Apply(TicketWorkflow workflow)
    {
        var changed = false;
        foreach (var status in workflow.Statuses)
        {
            if (TicketWorkflowStatusCategories.TryForKnownKey(status.Key, out var category) && status.Category != category)
            {
                status.SetCategory(category);
                changed = true;
            }
        }

        if (workflow.ProjectId == null && workflow.TemplateKind == TicketWorkflowTemplateKind.Custom)
        {
            if (workflow.IsDefault)
            {
                workflow.SetTemplateKind(TicketWorkflowTemplateKind.ServiceDesk);
                changed = true;
            }
            else if (string.Equals(workflow.Name, ScrumKanbanWorkflowFactory.Name, StringComparison.Ordinal))
            {
                workflow.SetTemplateKind(TicketWorkflowTemplateKind.ScrumKanban);
                changed = true;
            }
        }

        return changed;
    }
}
