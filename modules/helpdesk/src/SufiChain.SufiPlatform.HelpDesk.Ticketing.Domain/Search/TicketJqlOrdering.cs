using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public static class TicketJqlOrdering
{
    public static IQueryable<Ticket> Apply(IQueryable<Ticket> query, IReadOnlyList<TicketJqlSort>? sorts)
    {
        if (sorts == null || sorts.Count == 0)
        {
            return query.OrderByDescending(ticket => ticket.CreationTime).ThenByDescending(ticket => ticket.Id);
        }

        IOrderedQueryable<Ticket>? ordered = null;
        foreach (var sort in sorts)
        {
            ordered = ordered == null
                ? OrderFirst(query, sort)
                : OrderNext(ordered, sort);
        }

        return ordered!.ThenByDescending(ticket => ticket.Id);
    }

    private static IOrderedQueryable<Ticket> OrderFirst(IQueryable<Ticket> query, TicketJqlSort sort)
    {
        var name = sort.Field.Canonical;
        var desc = sort.Descending;
        return name switch
        {
            "id" => desc ? query.OrderByDescending(t => t.Id) : query.OrderBy(t => t.Id),
            "number" => desc ? query.OrderByDescending(t => t.Number) : query.OrderBy(t => t.Number),
            "subject" => desc ? query.OrderByDescending(t => t.Subject) : query.OrderBy(t => t.Subject),
            "description" => desc ? query.OrderByDescending(t => t.Description) : query.OrderBy(t => t.Description),
            "priority" => desc ? query.OrderByDescending(t => t.Priority) : query.OrderBy(t => t.Priority),
            "status" => desc ? query.OrderByDescending(t => t.WorkflowStatusId) : query.OrderBy(t => t.WorkflowStatusId),
            "assignee" => desc ? query.OrderByDescending(t => t.AssignedAgentId) : query.OrderBy(t => t.AssignedAgentId),
            "requester" => desc ? query.OrderByDescending(t => t.RequesterUserId) : query.OrderBy(t => t.RequesterUserId),
            "requesterContact" => desc ? query.OrderByDescending(t => t.RequesterContact) : query.OrderBy(t => t.RequesterContact),
            "project" => desc ? query.OrderByDescending(t => t.ProjectId) : query.OrderBy(t => t.ProjectId),
            "category" => desc ? query.OrderByDescending(t => t.CategoryId) : query.OrderBy(t => t.CategoryId),
            "queue" => desc ? query.OrderByDescending(t => t.WorkQueueId) : query.OrderBy(t => t.WorkQueueId),
            "organizationUnit" => desc ? query.OrderByDescending(t => t.OrganizationUnitId) : query.OrderBy(t => t.OrganizationUnitId),
            "channel" => desc ? query.OrderByDescending(t => t.ChannelOrigin) : query.OrderBy(t => t.ChannelOrigin),
            "sla" => desc ? query.OrderByDescending(t => t.SlaStatus) : query.OrderBy(t => t.SlaStatus),
            "created" => desc ? query.OrderByDescending(t => t.CreationTime) : query.OrderBy(t => t.CreationTime),
            "updated" => desc ? query.OrderByDescending(t => t.LastModificationTime) : query.OrderBy(t => t.LastModificationTime),
            "responseDue" => desc ? query.OrderByDescending(t => t.ResponseDueAt) : query.OrderBy(t => t.ResponseDueAt),
            "resolutionDue" => desc ? query.OrderByDescending(t => t.ResolutionDueAt) : query.OrderBy(t => t.ResolutionDueAt),
            "resolved" => desc ? query.OrderByDescending(t => t.ResolvedAt) : query.OrderBy(t => t.ResolvedAt),
            "closed" => desc ? query.OrderByDescending(t => t.ClosedAt) : query.OrderBy(t => t.ClosedAt),
            "issueType" => desc ? query.OrderByDescending(t => t.IssueTypeId) : query.OrderBy(t => t.IssueTypeId),
            "parent" => desc ? query.OrderByDescending(t => t.ParentTicketId) : query.OrderBy(t => t.ParentTicketId),
            "epic" => desc ? query.OrderByDescending(t => t.ParentTicketId) : query.OrderBy(t => t.ParentTicketId),
            "labels" => desc ? query.OrderByDescending(t => t.LabelNames) : query.OrderBy(t => t.LabelNames),
            "due" => desc ? query.OrderByDescending(t => t.DueDate) : query.OrderBy(t => t.DueDate),
            "sprint" => desc ? query.OrderByDescending(t => t.SprintId) : query.OrderBy(t => t.SprintId),
            "storyPoints" => desc ? query.OrderByDescending(t => t.StoryPoints) : query.OrderBy(t => t.StoryPoints),
            "originalEstimate" => desc ? query.OrderByDescending(t => t.OriginalEstimateMinutes) : query.OrderBy(t => t.OriginalEstimateMinutes),
            "remaining" => desc ? query.OrderByDescending(t => t.RemainingEstimateMinutes) : query.OrderBy(t => t.RemainingEstimateMinutes),
            "timeSpent" => desc ? query.OrderByDescending(t => t.TimeSpentMinutes) : query.OrderBy(t => t.TimeSpentMinutes),
            _ => desc ? query.OrderByDescending(t => t.CreationTime) : query.OrderBy(t => t.CreationTime)
        };
    }

    private static IOrderedQueryable<Ticket> OrderNext(IOrderedQueryable<Ticket> query, TicketJqlSort sort)
    {
        var name = sort.Field.Canonical;
        var desc = sort.Descending;
        return name switch
        {
            "id" => desc ? query.ThenByDescending(t => t.Id) : query.ThenBy(t => t.Id),
            "number" => desc ? query.ThenByDescending(t => t.Number) : query.ThenBy(t => t.Number),
            "subject" => desc ? query.ThenByDescending(t => t.Subject) : query.ThenBy(t => t.Subject),
            "description" => desc ? query.ThenByDescending(t => t.Description) : query.ThenBy(t => t.Description),
            "priority" => desc ? query.ThenByDescending(t => t.Priority) : query.ThenBy(t => t.Priority),
            "status" => desc ? query.ThenByDescending(t => t.WorkflowStatusId) : query.ThenBy(t => t.WorkflowStatusId),
            "assignee" => desc ? query.ThenByDescending(t => t.AssignedAgentId) : query.ThenBy(t => t.AssignedAgentId),
            "requester" => desc ? query.ThenByDescending(t => t.RequesterUserId) : query.ThenBy(t => t.RequesterUserId),
            "requesterContact" => desc ? query.ThenByDescending(t => t.RequesterContact) : query.ThenBy(t => t.RequesterContact),
            "project" => desc ? query.ThenByDescending(t => t.ProjectId) : query.ThenBy(t => t.ProjectId),
            "category" => desc ? query.ThenByDescending(t => t.CategoryId) : query.ThenBy(t => t.CategoryId),
            "queue" => desc ? query.ThenByDescending(t => t.WorkQueueId) : query.ThenBy(t => t.WorkQueueId),
            "organizationUnit" => desc ? query.ThenByDescending(t => t.OrganizationUnitId) : query.ThenBy(t => t.OrganizationUnitId),
            "channel" => desc ? query.ThenByDescending(t => t.ChannelOrigin) : query.ThenBy(t => t.ChannelOrigin),
            "sla" => desc ? query.ThenByDescending(t => t.SlaStatus) : query.ThenBy(t => t.SlaStatus),
            "created" => desc ? query.ThenByDescending(t => t.CreationTime) : query.ThenBy(t => t.CreationTime),
            "updated" => desc ? query.ThenByDescending(t => t.LastModificationTime) : query.ThenBy(t => t.LastModificationTime),
            "responseDue" => desc ? query.ThenByDescending(t => t.ResponseDueAt) : query.ThenBy(t => t.ResponseDueAt),
            "resolutionDue" => desc ? query.ThenByDescending(t => t.ResolutionDueAt) : query.ThenBy(t => t.ResolutionDueAt),
            "resolved" => desc ? query.ThenByDescending(t => t.ResolvedAt) : query.ThenBy(t => t.ResolvedAt),
            "closed" => desc ? query.ThenByDescending(t => t.ClosedAt) : query.ThenBy(t => t.ClosedAt),
            "issueType" => desc ? query.ThenByDescending(t => t.IssueTypeId) : query.ThenBy(t => t.IssueTypeId),
            "parent" => desc ? query.ThenByDescending(t => t.ParentTicketId) : query.ThenBy(t => t.ParentTicketId),
            "epic" => desc ? query.ThenByDescending(t => t.ParentTicketId) : query.ThenBy(t => t.ParentTicketId),
            "labels" => desc ? query.ThenByDescending(t => t.LabelNames) : query.ThenBy(t => t.LabelNames),
            "due" => desc ? query.ThenByDescending(t => t.DueDate) : query.ThenBy(t => t.DueDate),
            "sprint" => desc ? query.ThenByDescending(t => t.SprintId) : query.ThenBy(t => t.SprintId),
            "storyPoints" => desc ? query.ThenByDescending(t => t.StoryPoints) : query.ThenBy(t => t.StoryPoints),
            "originalEstimate" => desc ? query.ThenByDescending(t => t.OriginalEstimateMinutes) : query.ThenBy(t => t.OriginalEstimateMinutes),
            "remaining" => desc ? query.ThenByDescending(t => t.RemainingEstimateMinutes) : query.ThenBy(t => t.RemainingEstimateMinutes),
            "timeSpent" => desc ? query.ThenByDescending(t => t.TimeSpentMinutes) : query.ThenBy(t => t.TimeSpentMinutes),
            _ => desc ? query.ThenByDescending(t => t.CreationTime) : query.ThenBy(t => t.CreationTime)
        };
    }
}
