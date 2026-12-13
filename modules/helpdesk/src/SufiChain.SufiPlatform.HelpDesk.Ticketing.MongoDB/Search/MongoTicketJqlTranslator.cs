using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.MongoDB.Search;

/// <summary>
/// Translates a bound JQL tree into a MongoDB filter and sort. The repository applies the
/// filter with <c>Inject</c> on the ABP query so tenant and soft-delete filters stay in place.
/// </summary>
public static class MongoTicketJqlTranslator
{
    public static FilterDefinition<Ticket> Translate(TicketJqlNode? filter) =>
        filter == null ? Builders<Ticket>.Filter.Empty : TranslateNode(filter);

    public static SortDefinition<Ticket> TranslateSort(IReadOnlyList<TicketJqlSort>? sorts)
    {
        var builder = Builders<Ticket>.Sort;
        SortDefinition<Ticket>? sort = null;
        if (sorts != null)
        {
            foreach (var item in sorts)
            {
                var next = item.Descending ? Descending(item.Field.Canonical) : Ascending(item.Field.Canonical);
                sort = sort == null ? next : builder.Combine(sort, next);
            }
        }

        var id = builder.Descending(ticket => ticket.Id);
        var created = builder.Descending(ticket => ticket.CreationTime);
        if (sort == null)
        {
            return builder.Combine(created, id);
        }

        return builder.Combine(sort, id);
    }

    public static IQueryable<Ticket> Where(IQueryable<Ticket> source, TicketJqlNode? filter)
    {
        var definition = Translate(filter);
        return source.Where(_ => definition.Inject());
    }

    private static FilterDefinition<Ticket> TranslateNode(TicketJqlNode node) => node switch
    {
        TicketJqlConstantNode constant => constant.Value ? Builders<Ticket>.Filter.Empty : MatchNone(),
        TicketJqlNotNode not => Builders<Ticket>.Filter.Not(TranslateNode(not.Term)),
        TicketJqlAndNode and => And(and.Terms.Select(TranslateNode)),
        TicketJqlOrNode or => Or(or.Terms.Select(TranslateNode)),
        TicketJqlCompareNode compare => TranslateCompare(compare),
        _ => MatchNone()
    };

    private static FilterDefinition<Ticket> TranslateCompare(TicketJqlCompareNode compare)
    {
        var name = compare.Field.Canonical;
        return compare.Operator switch
        {
            TicketJqlOperator.IsEmpty => Empty(name, empty: true),
            TicketJqlOperator.IsNotEmpty => Empty(name, empty: false),
            TicketJqlOperator.Equal => Equal(name, compare.Values.FirstOrDefault()),
            TicketJqlOperator.NotEqual => Builders<Ticket>.Filter.Not(Equal(name, compare.Values.FirstOrDefault())),
            TicketJqlOperator.Contains => Contains(name, compare.Values.FirstOrDefault()?.Text ?? string.Empty),
            TicketJqlOperator.In => In(name, compare.Values),
            TicketJqlOperator.NotIn => Builders<Ticket>.Filter.Not(In(name, compare.Values)),
            TicketJqlOperator.GreaterThan => Compare(name, compare.Values.FirstOrDefault(), "gt"),
            TicketJqlOperator.GreaterThanOrEqual => Compare(name, compare.Values.FirstOrDefault(), "gte"),
            TicketJqlOperator.LessThan => Compare(name, compare.Values.FirstOrDefault(), "lt"),
            TicketJqlOperator.LessThanOrEqual => Compare(name, compare.Values.FirstOrDefault(), "lte"),
            _ => MatchNone()
        };
    }

    private static FilterDefinition<Ticket> Equal(string field, TicketJqlValue? value)
    {
        if (value == null)
        {
            return MatchNone();
        }

        var filter = Builders<Ticket>.Filter;
        return field switch
        {
            "id" when value.Guid is Guid id => filter.Eq(ticket => ticket.Id, id),
            "number" => filter.Eq(ticket => ticket.Number, value.Text ?? string.Empty),
            "subject" => filter.Eq(ticket => ticket.Subject, value.Text ?? string.Empty),
            "description" => filter.Eq(ticket => ticket.Description, value.Text ?? string.Empty),
            "requesterContact" => filter.Eq(ticket => ticket.RequesterContact, value.Text),
            "priority" when value.EnumNumber is int priority => filter.Eq(ticket => ticket.Priority, (TicketPriority)priority),
            "status" when value.Guid is Guid status => filter.Eq(ticket => ticket.WorkflowStatusId, status),
            "assignee" when value.Guid is Guid assignee => filter.Eq(ticket => ticket.AssignedAgentId, assignee),
            "requester" when value.Guid is Guid requester => filter.Eq(ticket => ticket.RequesterUserId, requester),
            "project" when value.Guid is Guid project => filter.Eq(ticket => ticket.ProjectId, project),
            "category" when value.Guid is Guid category => filter.Eq(ticket => ticket.CategoryId, category),
            "queue" when value.Guid is Guid queue => filter.Eq(ticket => ticket.WorkQueueId, queue),
            "organizationUnit" when value.Guid is Guid ou => filter.Eq(ticket => ticket.OrganizationUnitId, ou),
            "channel" when value.EnumNumber is int channel => filter.Eq(ticket => ticket.ChannelOrigin, (TicketChannelOrigin)channel),
            "sla" when value.EnumNumber is int sla => filter.Eq(ticket => ticket.SlaStatus, (TicketSlaStatus)sla),
            "created" when value.Instant is DateTime created => filter.Eq(ticket => ticket.CreationTime, created),
            "updated" when value.Instant is DateTime updated => filter.Eq(ticket => ticket.LastModificationTime, updated),
            "responseDue" when value.Instant is DateTime responseDue => filter.Eq(ticket => ticket.ResponseDueAt, responseDue),
            "resolutionDue" when value.Instant is DateTime resolutionDue => filter.Eq(ticket => ticket.ResolutionDueAt, resolutionDue),
            "resolved" when value.Instant is DateTime resolved => filter.Eq(ticket => ticket.ResolvedAt, resolved),
            "closed" when value.Instant is DateTime closed => filter.Eq(ticket => ticket.ClosedAt, closed),
            "issueType" when value.Guid is Guid issueType => filter.Eq(ticket => ticket.IssueTypeId, issueType),
            "parent" when value.Guid is Guid parent => filter.Eq(ticket => ticket.ParentTicketId, parent),
            "epic" when value.Guid is Guid epic => filter.Eq(ticket => ticket.ParentTicketId, epic),
            "labels" => filter.Regex(ticket => ticket.LabelNames, new BsonRegularExpression(Regex.Escape(value.Text ?? string.Empty))),
            "due" when value.Instant is DateTime due => filter.Eq(ticket => ticket.DueDate, due),
            "sprint" when value.Guid is Guid sprint => filter.Eq(ticket => ticket.SprintId, sprint),
            "storyPoints" when value.Number is decimal points => filter.Eq(ticket => ticket.StoryPoints, points),
            "originalEstimate" when value.Number is decimal original => filter.Eq(ticket => ticket.OriginalEstimateMinutes, (int)original),
            "remaining" when value.Number is decimal remaining => filter.Eq(ticket => ticket.RemainingEstimateMinutes, (int)remaining),
            "timeSpent" when value.Number is decimal spent => filter.Eq(ticket => ticket.TimeSpentMinutes, (int)spent),
            _ => MatchNone()
        };
    }

    private static FilterDefinition<Ticket> Contains(string field, string text)
    {
        var pattern = new BsonRegularExpression(Regex.Escape(text));
        var filter = Builders<Ticket>.Filter;
        return field switch
        {
            "number" => filter.Regex(ticket => ticket.Number, pattern),
            "subject" => filter.Regex(ticket => ticket.Subject, pattern),
            "description" => filter.Regex(ticket => ticket.Description, pattern),
            "requesterContact" => filter.Regex(ticket => ticket.RequesterContact, pattern),
            "labels" => filter.Regex(ticket => ticket.LabelNames, pattern),
            _ => MatchNone()
        };
    }

    private static FilterDefinition<Ticket> In(string field, IReadOnlyList<TicketJqlValue> values)
    {
        if (values.Count == 0)
        {
            return MatchNone();
        }

        var filter = Builders<Ticket>.Filter;
        var ids = values.Where(value => value.Guid.HasValue).Select(value => value.Guid!.Value).ToList();
        var texts = values.Select(value => value.Text ?? string.Empty).ToList();
        var numbers = values.Where(value => value.Number.HasValue).Select(value => value.Number!.Value).ToList();
        var whole = numbers.Select(number => (int)number).ToList();
        var instants = values.Where(value => value.Instant.HasValue).Select(value => value.Instant!.Value).ToList();
        return field switch
        {
            "id" => filter.In(ticket => ticket.Id, ids),
            "number" => filter.In(ticket => ticket.Number, texts),
            "subject" => filter.In(ticket => ticket.Subject, texts),
            "description" => filter.In(ticket => ticket.Description, texts),
            "requesterContact" => filter.In(ticket => ticket.RequesterContact, texts),
            "priority" => filter.In(ticket => ticket.Priority, values.Where(value => value.EnumNumber.HasValue).Select(value => (TicketPriority)value.EnumNumber!.Value)),
            "status" => filter.In(ticket => ticket.WorkflowStatusId, ids),
            "assignee" => filter.In(ticket => ticket.AssignedAgentId, ids.Cast<Guid?>()),
            "requester" => filter.In(ticket => ticket.RequesterUserId, ids.Cast<Guid?>()),
            "project" => filter.In(ticket => ticket.ProjectId, ids.Cast<Guid?>()),
            "category" => filter.In(ticket => ticket.CategoryId, ids.Cast<Guid?>()),
            "queue" => filter.In(ticket => ticket.WorkQueueId, ids.Cast<Guid?>()),
            "organizationUnit" => filter.In(ticket => ticket.OrganizationUnitId, ids.Cast<Guid?>()),
            "channel" => filter.In(ticket => ticket.ChannelOrigin, values.Where(value => value.EnumNumber.HasValue).Select(value => (TicketChannelOrigin)value.EnumNumber!.Value)),
            "sla" => filter.In(ticket => ticket.SlaStatus, values.Where(value => value.EnumNumber.HasValue).Select(value => (TicketSlaStatus)value.EnumNumber!.Value)),
            "issueType" => filter.In(ticket => ticket.IssueTypeId, ids.Cast<Guid?>()),
            "parent" => filter.In(ticket => ticket.ParentTicketId, ids.Cast<Guid?>()),
            "epic" => filter.In(ticket => ticket.ParentTicketId, ids.Cast<Guid?>()),
            "sprint" => filter.In(ticket => ticket.SprintId, ids.Cast<Guid?>()),
            "due" => filter.In(ticket => ticket.DueDate, instants.Cast<DateTime?>()),
            "storyPoints" => filter.In(ticket => ticket.StoryPoints, numbers.Cast<decimal?>()),
            "originalEstimate" => filter.In(ticket => ticket.OriginalEstimateMinutes, whole.Cast<int?>()),
            "remaining" => filter.In(ticket => ticket.RemainingEstimateMinutes, whole.Cast<int?>()),
            "timeSpent" => filter.In(ticket => ticket.TimeSpentMinutes, whole),
            "labels" => LabelIn(texts),
            _ => MatchNone()
        };
    }

    private static FilterDefinition<Ticket> Empty(string field, bool empty)
    {
        var filter = Builders<Ticket>.Filter;
        FilterDefinition<Ticket> match = field switch
        {
            "number" => filter.Eq(ticket => ticket.Number, string.Empty),
            "subject" => filter.Eq(ticket => ticket.Subject, string.Empty),
            "description" => filter.Eq(ticket => ticket.Description, string.Empty),
            "requesterContact" => filter.Or(
                filter.Eq(ticket => ticket.RequesterContact, null),
                filter.Eq(ticket => ticket.RequesterContact, string.Empty)),
            "assignee" => filter.Eq(ticket => ticket.AssignedAgentId, null),
            "requester" => filter.Eq(ticket => ticket.RequesterUserId, null),
            "project" => filter.Eq(ticket => ticket.ProjectId, null),
            "category" => filter.Eq(ticket => ticket.CategoryId, null),
            "queue" => filter.Eq(ticket => ticket.WorkQueueId, null),
            "organizationUnit" => filter.Eq(ticket => ticket.OrganizationUnitId, null),
            "updated" => filter.Eq(ticket => ticket.LastModificationTime, null),
            "responseDue" => filter.Eq(ticket => ticket.ResponseDueAt, null),
            "resolutionDue" => filter.Eq(ticket => ticket.ResolutionDueAt, null),
            "resolved" => filter.Eq(ticket => ticket.ResolvedAt, null),
            "closed" => filter.Eq(ticket => ticket.ClosedAt, null),
            "issueType" => filter.Eq(ticket => ticket.IssueTypeId, null),
            "parent" => filter.Eq(ticket => ticket.ParentTicketId, null),
            "epic" => filter.Eq(ticket => ticket.ParentTicketId, null),
            "sprint" => filter.Eq(ticket => ticket.SprintId, null),
            "due" => filter.Eq(ticket => ticket.DueDate, null),
            "storyPoints" => filter.Eq(ticket => ticket.StoryPoints, null),
            "originalEstimate" => filter.Eq(ticket => ticket.OriginalEstimateMinutes, null),
            "remaining" => filter.Eq(ticket => ticket.RemainingEstimateMinutes, null),
            "timeSpent" => filter.Eq(ticket => ticket.TimeSpentMinutes, 0),
            "labels" => filter.Or(
                filter.Eq(ticket => ticket.LabelNames, null),
                filter.Eq(ticket => ticket.LabelNames, string.Empty)),
            _ => MatchNone()
        };
        return empty ? match : filter.Not(match);
    }

    private static FilterDefinition<Ticket> Compare(string field, TicketJqlValue? value, string op)
    {
        if (value == null)
        {
            return MatchNone();
        }

        var filter = Builders<Ticket>.Filter;
        if (field == "priority" && value.EnumNumber is int priority)
        {
            return ComparePriority((TicketPriority)priority, op);
        }

        if (value.Number is decimal number)
        {
            var whole = (int)number;
            return (field, op) switch
            {
                ("storyPoints", "gt") => filter.Gt(ticket => ticket.StoryPoints, number),
                ("storyPoints", "gte") => filter.Gte(ticket => ticket.StoryPoints, number),
                ("storyPoints", "lt") => filter.Lt(ticket => ticket.StoryPoints, number),
                ("storyPoints", "lte") => filter.Lte(ticket => ticket.StoryPoints, number),
                ("originalEstimate", "gt") => filter.Gt(ticket => ticket.OriginalEstimateMinutes, whole),
                ("originalEstimate", "gte") => filter.Gte(ticket => ticket.OriginalEstimateMinutes, whole),
                ("originalEstimate", "lt") => filter.Lt(ticket => ticket.OriginalEstimateMinutes, whole),
                ("originalEstimate", "lte") => filter.Lte(ticket => ticket.OriginalEstimateMinutes, whole),
                ("remaining", "gt") => filter.Gt(ticket => ticket.RemainingEstimateMinutes, whole),
                ("remaining", "gte") => filter.Gte(ticket => ticket.RemainingEstimateMinutes, whole),
                ("remaining", "lt") => filter.Lt(ticket => ticket.RemainingEstimateMinutes, whole),
                ("remaining", "lte") => filter.Lte(ticket => ticket.RemainingEstimateMinutes, whole),
                ("timeSpent", "gt") => filter.Gt(ticket => ticket.TimeSpentMinutes, whole),
                ("timeSpent", "gte") => filter.Gte(ticket => ticket.TimeSpentMinutes, whole),
                ("timeSpent", "lt") => filter.Lt(ticket => ticket.TimeSpentMinutes, whole),
                ("timeSpent", "lte") => filter.Lte(ticket => ticket.TimeSpentMinutes, whole),
                _ => MatchNone()
            };
        }

        if (value.Instant is not DateTime moment)
        {
            return MatchNone();
        }

        return (field, op) switch
        {
            ("created", "gt") => filter.Gt(ticket => ticket.CreationTime, moment),
            ("created", "gte") => filter.Gte(ticket => ticket.CreationTime, moment),
            ("created", "lt") => filter.Lt(ticket => ticket.CreationTime, moment),
            ("created", "lte") => filter.Lte(ticket => ticket.CreationTime, moment),
            ("updated", "gt") => filter.Gt(ticket => ticket.LastModificationTime, moment),
            ("updated", "gte") => filter.Gte(ticket => ticket.LastModificationTime, moment),
            ("updated", "lt") => filter.Lt(ticket => ticket.LastModificationTime, moment),
            ("updated", "lte") => filter.Lte(ticket => ticket.LastModificationTime, moment),
            ("responseDue", "gt") => filter.Gt(ticket => ticket.ResponseDueAt, moment),
            ("responseDue", "gte") => filter.Gte(ticket => ticket.ResponseDueAt, moment),
            ("responseDue", "lt") => filter.Lt(ticket => ticket.ResponseDueAt, moment),
            ("responseDue", "lte") => filter.Lte(ticket => ticket.ResponseDueAt, moment),
            ("resolutionDue", "gt") => filter.Gt(ticket => ticket.ResolutionDueAt, moment),
            ("resolutionDue", "gte") => filter.Gte(ticket => ticket.ResolutionDueAt, moment),
            ("resolutionDue", "lt") => filter.Lt(ticket => ticket.ResolutionDueAt, moment),
            ("resolutionDue", "lte") => filter.Lte(ticket => ticket.ResolutionDueAt, moment),
            ("resolved", "gt") => filter.Gt(ticket => ticket.ResolvedAt, moment),
            ("resolved", "gte") => filter.Gte(ticket => ticket.ResolvedAt, moment),
            ("resolved", "lt") => filter.Lt(ticket => ticket.ResolvedAt, moment),
            ("resolved", "lte") => filter.Lte(ticket => ticket.ResolvedAt, moment),
            ("closed", "gt") => filter.Gt(ticket => ticket.ClosedAt, moment),
            ("closed", "gte") => filter.Gte(ticket => ticket.ClosedAt, moment),
            ("closed", "lt") => filter.Lt(ticket => ticket.ClosedAt, moment),
            ("closed", "lte") => filter.Lte(ticket => ticket.ClosedAt, moment),
            ("due", "gt") => filter.Gt(ticket => ticket.DueDate, moment),
            ("due", "gte") => filter.Gte(ticket => ticket.DueDate, moment),
            ("due", "lt") => filter.Lt(ticket => ticket.DueDate, moment),
            ("due", "lte") => filter.Lte(ticket => ticket.DueDate, moment),
            _ => MatchNone()
        };
    }

    private static FilterDefinition<Ticket> LabelIn(IReadOnlyList<string> needles)
    {
        if (needles.Count == 0)
        {
            return MatchNone();
        }

        var filter = Builders<Ticket>.Filter;
        var parts = needles.Select(needle => filter.Regex(
            ticket => ticket.LabelNames,
            new BsonRegularExpression(Regex.Escape(needle))));
        return needles.Count == 1 ? parts.First() : filter.Or(parts);
    }

    private static FilterDefinition<Ticket> ComparePriority(TicketPriority priority, string op)
    {
        var filter = Builders<Ticket>.Filter;
        return op switch
        {
            "gt" => filter.Gt(ticket => ticket.Priority, priority),
            "gte" => filter.Gte(ticket => ticket.Priority, priority),
            "lt" => filter.Lt(ticket => ticket.Priority, priority),
            _ => filter.Lte(ticket => ticket.Priority, priority)
        };
    }

    private static SortDefinition<Ticket> Ascending(string field)
    {
        var sort = Builders<Ticket>.Sort;
        return field switch
        {
            "id" => sort.Ascending(ticket => ticket.Id),
            "number" => sort.Ascending(ticket => ticket.Number),
            "subject" => sort.Ascending(ticket => ticket.Subject),
            "description" => sort.Ascending(ticket => ticket.Description),
            "priority" => sort.Ascending(ticket => ticket.Priority),
            "status" => sort.Ascending(ticket => ticket.WorkflowStatusId),
            "assignee" => sort.Ascending(ticket => ticket.AssignedAgentId),
            "requester" => sort.Ascending(ticket => ticket.RequesterUserId),
            "requesterContact" => sort.Ascending(ticket => ticket.RequesterContact),
            "project" => sort.Ascending(ticket => ticket.ProjectId),
            "category" => sort.Ascending(ticket => ticket.CategoryId),
            "queue" => sort.Ascending(ticket => ticket.WorkQueueId),
            "organizationUnit" => sort.Ascending(ticket => ticket.OrganizationUnitId),
            "channel" => sort.Ascending(ticket => ticket.ChannelOrigin),
            "sla" => sort.Ascending(ticket => ticket.SlaStatus),
            "created" => sort.Ascending(ticket => ticket.CreationTime),
            "updated" => sort.Ascending(ticket => ticket.LastModificationTime),
            "responseDue" => sort.Ascending(ticket => ticket.ResponseDueAt),
            "resolutionDue" => sort.Ascending(ticket => ticket.ResolutionDueAt),
            "resolved" => sort.Ascending(ticket => ticket.ResolvedAt),
            "closed" => sort.Ascending(ticket => ticket.ClosedAt),
            "issueType" => sort.Ascending(ticket => ticket.IssueTypeId),
            "parent" => sort.Ascending(ticket => ticket.ParentTicketId),
            "epic" => sort.Ascending(ticket => ticket.ParentTicketId),
            "labels" => sort.Ascending(ticket => ticket.LabelNames),
            "due" => sort.Ascending(ticket => ticket.DueDate),
            "sprint" => sort.Ascending(ticket => ticket.SprintId),
            "storyPoints" => sort.Ascending(ticket => ticket.StoryPoints),
            "originalEstimate" => sort.Ascending(ticket => ticket.OriginalEstimateMinutes),
            "remaining" => sort.Ascending(ticket => ticket.RemainingEstimateMinutes),
            "timeSpent" => sort.Ascending(ticket => ticket.TimeSpentMinutes),
            _ => sort.Ascending(ticket => ticket.CreationTime)
        };
    }

    private static SortDefinition<Ticket> Descending(string field)
    {
        var sort = Builders<Ticket>.Sort;
        return field switch
        {
            "id" => sort.Descending(ticket => ticket.Id),
            "number" => sort.Descending(ticket => ticket.Number),
            "subject" => sort.Descending(ticket => ticket.Subject),
            "description" => sort.Descending(ticket => ticket.Description),
            "priority" => sort.Descending(ticket => ticket.Priority),
            "status" => sort.Descending(ticket => ticket.WorkflowStatusId),
            "assignee" => sort.Descending(ticket => ticket.AssignedAgentId),
            "requester" => sort.Descending(ticket => ticket.RequesterUserId),
            "requesterContact" => sort.Descending(ticket => ticket.RequesterContact),
            "project" => sort.Descending(ticket => ticket.ProjectId),
            "category" => sort.Descending(ticket => ticket.CategoryId),
            "queue" => sort.Descending(ticket => ticket.WorkQueueId),
            "organizationUnit" => sort.Descending(ticket => ticket.OrganizationUnitId),
            "channel" => sort.Descending(ticket => ticket.ChannelOrigin),
            "sla" => sort.Descending(ticket => ticket.SlaStatus),
            "created" => sort.Descending(ticket => ticket.CreationTime),
            "updated" => sort.Descending(ticket => ticket.LastModificationTime),
            "responseDue" => sort.Descending(ticket => ticket.ResponseDueAt),
            "resolutionDue" => sort.Descending(ticket => ticket.ResolutionDueAt),
            "resolved" => sort.Descending(ticket => ticket.ResolvedAt),
            "closed" => sort.Descending(ticket => ticket.ClosedAt),
            "issueType" => sort.Descending(ticket => ticket.IssueTypeId),
            "parent" => sort.Descending(ticket => ticket.ParentTicketId),
            "epic" => sort.Descending(ticket => ticket.ParentTicketId),
            "labels" => sort.Descending(ticket => ticket.LabelNames),
            "due" => sort.Descending(ticket => ticket.DueDate),
            "sprint" => sort.Descending(ticket => ticket.SprintId),
            "storyPoints" => sort.Descending(ticket => ticket.StoryPoints),
            "originalEstimate" => sort.Descending(ticket => ticket.OriginalEstimateMinutes),
            "remaining" => sort.Descending(ticket => ticket.RemainingEstimateMinutes),
            "timeSpent" => sort.Descending(ticket => ticket.TimeSpentMinutes),
            _ => sort.Descending(ticket => ticket.CreationTime)
        };
    }

    private static FilterDefinition<Ticket> And(IEnumerable<FilterDefinition<Ticket>> filters)
    {
        var list = filters.ToList();
        return list.Count == 1 ? list[0] : Builders<Ticket>.Filter.And(list);
    }

    private static FilterDefinition<Ticket> Or(IEnumerable<FilterDefinition<Ticket>> filters)
    {
        var list = filters.ToList();
        return list.Count == 1 ? list[0] : Builders<Ticket>.Filter.Or(list);
    }

    private static FilterDefinition<Ticket> MatchNone() =>
        Builders<Ticket>.Filter.In(ticket => ticket.Id, Array.Empty<Guid>());
}
