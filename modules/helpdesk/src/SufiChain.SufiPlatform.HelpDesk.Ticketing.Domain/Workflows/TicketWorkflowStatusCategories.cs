namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Maps the seeded status keys onto the three board categories.
/// </summary>
public static class TicketWorkflowStatusCategories
{
    public static bool TryForKnownKey(string? key, out TicketWorkflowStatusCategory category)
    {
        switch (key)
        {
            case TicketWorkflowStatusKeys.New:
            case TicketWorkflowStatusKeys.Assigned:
            case TicketWorkflowStatusKeys.ToDo:
                category = TicketWorkflowStatusCategory.ToDo;
                return true;
            case TicketWorkflowStatusKeys.InProgress:
            case TicketWorkflowStatusKeys.WaitingCustomer:
            case TicketWorkflowStatusKeys.WaitingThirdParty:
                category = TicketWorkflowStatusCategory.InProgress;
                return true;
            case TicketWorkflowStatusKeys.Resolved:
            case TicketWorkflowStatusKeys.Closed:
            case TicketWorkflowStatusKeys.Cancelled:
            case TicketWorkflowStatusKeys.Done:
                category = TicketWorkflowStatusCategory.Done;
                return true;
            default:
                category = TicketWorkflowStatusCategory.ToDo;
                return false;
        }
    }
}
