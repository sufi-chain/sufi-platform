namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Blazor.Pages.Tickets;

/// <summary>
/// New-ticket routes. A board or list that already has a project passes it as <c>projectId</c>
/// so the form opens on that project. V13B's board create action should use <see cref="Agent"/>.
/// </summary>
public static class TicketCreateLink
{
    public const string AgentPath = "/panel/helpdesk/work?create=1";

    public const string PortalPath = "/panel/portal/helpdesk/my-tickets/new";

    public static string Agent(Guid? projectId) => WithProject(AgentPath, projectId);

    public static string Portal(Guid? projectId) => WithProject(PortalPath, projectId);

    public static string WithProject(string path, Guid? projectId) =>
        projectId is Guid id && id != Guid.Empty
            ? path + (path.Contains('?') ? "&" : "?") + "projectId=" + id.ToString("D")
            : path;
}
