namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;

public static class TicketIssueTypeFactory
{
    public static IReadOnlyList<TicketIssueType> CreateDefaults(Guid? tenantId, Guid projectId, Func<Guid> nextId, Guid? defaultWorkflowId)
    {
        var types = new[]
        {
            Draft(TicketIssueTypeKeys.Epic, "Epic", TicketIssueTypeLevel.Epic, 1, "layers", "#6554C0"),
            Draft(TicketIssueTypeKeys.Story, "Story", TicketIssueTypeLevel.Story, 2, "book-open", "#36B37E"),
            Draft(TicketIssueTypeKeys.Task, "Task", TicketIssueTypeLevel.Subtask, 3, "check-square", "#4C9AFF"),
            Draft(TicketIssueTypeKeys.Bug, "Bug", TicketIssueTypeLevel.Subtask, 4, "bug", "#FF5630")
        };

        if (defaultWorkflowId.HasValue)
        {
            foreach (var type in types)
            {
                type.SetDefaultWorkflow(defaultWorkflowId);
            }
        }

        return types;

        TicketIssueType Draft(string key, string name, TicketIssueTypeLevel level, int order, string icon, string color) =>
            new(nextId(), tenantId, projectId, key, name, level, order, icon, color);
    }
}
