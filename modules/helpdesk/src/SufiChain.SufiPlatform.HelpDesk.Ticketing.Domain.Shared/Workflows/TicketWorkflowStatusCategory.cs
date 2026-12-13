namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Board and report grouping for a workflow status. SLA still follows the status flags.
/// </summary>
public enum TicketWorkflowStatusCategory
{
    ToDo = 0,
    InProgress = 1,
    Done = 2
}
