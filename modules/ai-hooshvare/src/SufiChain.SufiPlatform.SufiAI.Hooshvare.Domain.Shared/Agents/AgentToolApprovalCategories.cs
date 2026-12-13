namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// Host-minimum approval categories. Tenants can add rules. They cannot remove these.
/// </summary>
public static class AgentToolApprovalCategories
{
    public const string Publish = "publish";

    public const string Send = "send";

    public const string Payment = "payment";

    public const string CalendarAgent = "calendar-agent";

    public const string HelpDeskAgent = "helpdesk-agent";

    public static readonly IReadOnlyList<string> HostMinimum =
    [
        Publish,
        Send,
        Payment,
        CalendarAgent,
        HelpDeskAgent
    ];
}
