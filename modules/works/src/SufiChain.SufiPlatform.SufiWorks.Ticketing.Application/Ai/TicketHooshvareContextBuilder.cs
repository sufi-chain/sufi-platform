using SufiChain.SufiPlatform.SufiWorks.KnowledgeBase.Hooshvare;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Hooshvare;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Ai;

/// <summary>
/// Builds the authoritative <c>hooshvareContext</c> payload for HelpDesk ticket hooshvares.
/// </summary>
public static class TicketHooshvareContextBuilder
{
    public const int MaxHistoryComments = 10;

    public static string BuildAgentReplyMetadataJson(Ticket ticket, Guid ticketId, string instruction)
    {
        return HooshvareRequestContextMetadata.BuildJson(BuildAgentReplyContext(ticket, ticketId, instruction));
    }

    public static string BuildTriageMetadataJson(Ticket ticket, Guid ticketId)
    {
        return HooshvareRequestContextMetadata.BuildJson(BuildTriageContext(ticket, ticketId));
    }

    public static string BuildKbDraftMetadataJson(Ticket ticket, Guid projectId)
    {
        return HooshvareRequestContextMetadata.BuildJson(BuildKbDraftContext(ticket, projectId));
    }

    public static Dictionary<string, string> BuildAgentReplyContext(Ticket ticket, Guid ticketId, string instruction)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [HelpDeskAgentReplyHooshvareKeys.Context.ProjectId] = (ticket.ProjectId ?? Guid.Empty).ToString("D"),
            [HelpDeskAgentReplyHooshvareKeys.Context.TicketId] = ticketId.ToString("D"),
            [HelpDeskAgentReplyHooshvareKeys.Context.Subject] = ticket.Subject ?? string.Empty,
            [HelpDeskAgentReplyHooshvareKeys.Context.Description] = ticket.Description ?? string.Empty,
            [HelpDeskAgentReplyHooshvareKeys.Context.Thread] = BuildThreadText(ticket),
            [HelpDeskAgentReplyHooshvareKeys.Context.Instruction] = instruction
        };
    }

    public static Dictionary<string, string> BuildTriageContext(Ticket ticket, Guid ticketId)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [HelpDeskTicketTriageHooshvareKeys.Context.ProjectId] = (ticket.ProjectId ?? Guid.Empty).ToString("D"),
            [HelpDeskTicketTriageHooshvareKeys.Context.TicketId] = ticketId.ToString("D"),
            [HelpDeskTicketTriageHooshvareKeys.Context.Subject] = ticket.Subject ?? string.Empty,
            [HelpDeskTicketTriageHooshvareKeys.Context.Description] = ticket.Description ?? string.Empty,
            [HelpDeskTicketTriageHooshvareKeys.Context.Thread] = BuildThreadText(ticket),
            [HelpDeskTicketTriageHooshvareKeys.Context.Priority] = ticket.Priority.ToString()
        };
    }

    public static Dictionary<string, string> BuildKbDraftContext(Ticket ticket, Guid projectId)
    {
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [HelpDeskKbDraftHooshvareKeys.Context.ProjectId] = projectId.ToString("D"),
            [HelpDeskKbDraftHooshvareKeys.Context.TicketId] = ticket.Id.ToString("D"),
            [HelpDeskKbDraftHooshvareKeys.Context.Subject] = ticket.Subject ?? string.Empty,
            [HelpDeskKbDraftHooshvareKeys.Context.Description] = ticket.Description ?? string.Empty,
            [HelpDeskKbDraftHooshvareKeys.Context.Thread] = BuildThreadText(ticket, takeLast: false)
        };
    }

    public static string BuildThreadText(Ticket ticket, bool takeLast = true)
    {
        var comments = takeLast
            ? ticket.Comments.OrderBy(c => c.CreationTime).TakeLast(MaxHistoryComments).ToList()
            : ticket.Comments.OrderBy(c => c.CreationTime).ToList();
        if (comments.Count == 0)
        {
            return "(no comments yet)";
        }

        return string.Join("\n\n", comments.Select(c => $"[{c.SenderKind}] {c.Body}"));
    }
}
