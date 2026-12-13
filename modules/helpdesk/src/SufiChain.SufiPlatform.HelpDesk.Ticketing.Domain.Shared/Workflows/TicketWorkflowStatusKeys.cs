namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

/// <summary>
/// Keys of the seeded default service workflow. Custom workflows use their own keys.
/// </summary>
public static class TicketWorkflowStatusKeys
{
    public const string New = "New";
    public const string Assigned = "Assigned";
    public const string InProgress = "InProgress";
    public const string WaitingCustomer = "WaitingCustomer";
    public const string WaitingThirdParty = "WaitingThirdParty";
    public const string Resolved = "Resolved";
    public const string Closed = "Closed";
    public const string Cancelled = "Cancelled";

    /// <summary>Kanban column. Not one of the eight service-desk statuses.</summary>
    public const string ToDo = "ToDo";

    /// <summary>Kanban column. Not one of the eight service-desk statuses.</summary>
    public const string Done = "Done";

    public const string LocalizationPrefix = "TicketStatus:";

    public static string LocalizationKey(string key) => LocalizationPrefix + key;
}
