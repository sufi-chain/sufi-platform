using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Permissions;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiAI;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

/// <summary>
/// Ticket actions a person can already do by hand. The tool calls the ticket service.
/// </summary>
[Authorize]
public class TicketAgentMcpAppService : SufiApplicationService
{
    private readonly ITicketAppService _tickets;

    public TicketAgentMcpAppService(ITicketAppService tickets)
    {
        _tickets = tickets;
    }

    [SufiAiMcpTool(
        "helpdesk.search_tickets",
        "Finds tickets by the person's name, a place, or other words in the subject. Read only.",
        Category = "HelpDesk Ticketing",
        RequiresPermission = true,
        PermissionName = TicketingPermissions.Tickets.Default,
        ReadOnly = true,
        Effect = AgentActionEffect.Read)]
    public virtual async Task<string> SearchAsync(string words)
    {
        var page = await _tickets.GetListAsync(new GetTicketsInput
        {
            Keyword = words,
            MaxResultCount = 10
        });
        if (page.Items.Count == 0)
        {
            return "No matching job.";
        }

        return string.Join("; ", page.Items.Select(item => item.Id + " " + item.Subject));
    }

    [SufiAiMcpTool(
        "helpdesk.create_ticket",
        "Creates a ticket the user asked for. Search first so the same job is not created twice. This does not publish or send a customer message.",
        Category = "HelpDesk Ticketing",
        RequiresPermission = true,
        PermissionName = TicketingPermissions.Tickets.Create,
        Effect = AgentActionEffect.Write)]
    public virtual async Task<string> CreateAsync(string subject, string description, Guid? projectId, Guid? assignedAgentId)
    {
        var existing = await _tickets.GetListAsync(new GetTicketsInput
        {
            Keyword = subject,
            ProjectId = projectId,
            MaxResultCount = 5
        });
        var match = existing.Items.FirstOrDefault(item =>
            string.Equals(item.Subject, subject, StringComparison.OrdinalIgnoreCase));
        if (match != null)
        {
            return "Already exists: " + match.Id;
        }

        var ticket = await _tickets.CreateAsync(new CreateTicketInput
        {
            Subject = subject,
            Description = description,
            ProjectId = projectId,
            AssignedAgentId = assignedAgentId
        });
        return ticket.Id + " " + ticket.Number;
    }

    [SufiAiMcpTool(
        "helpdesk.assign_ticket",
        "Assigns an existing ticket to a user. Search the ticket and the user first.",
        Category = "HelpDesk Ticketing",
        RequiresPermission = true,
        PermissionName = TicketingPermissions.Assign,
        Effect = AgentActionEffect.Write)]
    public virtual async Task<string> AssignAsync(Guid ticketId, Guid agentId)
    {
        var ticket = await _tickets.AssignAsync(ticketId, agentId);
        return ticket.Id.ToString();
    }
}
