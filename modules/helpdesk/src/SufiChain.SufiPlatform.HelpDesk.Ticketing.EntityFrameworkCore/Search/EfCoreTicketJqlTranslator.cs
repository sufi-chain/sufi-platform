using System.Linq.Expressions;
using System.Reflection;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.EntityFrameworkCore.Search;

/// <summary>
/// Translates a bound JQL tree into LINQ shapes Entity Framework Core can send to SQL:
/// equality, comparisons, string Contains, and boolean composition. No method calls that
/// EF cannot translate.
/// </summary>
public static class EfCoreTicketJqlTranslator
{
    public static Expression<Func<Ticket, bool>> Translate(TicketJqlNode? filter) =>
        filter == null ? ticket => true : TranslateNode(filter);

    public static IQueryable<Ticket> Where(IQueryable<Ticket> source, TicketJqlNode? filter) =>
        source.Where(Translate(filter));

    private static Expression<Func<Ticket, bool>> TranslateNode(TicketJqlNode node) => node switch
    {
        TicketJqlConstantNode constant => constant.Value ? ticket => true : ticket => false,
        TicketJqlNotNode not => Negate(TranslateNode(not.Term)),
        TicketJqlAndNode and => and.Terms.Select(TranslateNode).Aggregate(Combine(Expression.AndAlso)),
        TicketJqlOrNode or => or.Terms.Select(TranslateNode).Aggregate(Combine(Expression.OrElse)),
        TicketJqlCompareNode compare => TranslateCompare(compare),
        _ => ticket => false
    };

    private static Expression<Func<Ticket, bool>> TranslateCompare(TicketJqlCompareNode compare)
    {
        var name = compare.Field.Canonical;
        return compare.Operator switch
        {
            TicketJqlOperator.IsEmpty => Empty(name, empty: true),
            TicketJqlOperator.IsNotEmpty => Empty(name, empty: false),
            TicketJqlOperator.Equal => Equal(name, compare.Values.FirstOrDefault()),
            TicketJqlOperator.NotEqual => Negate(Equal(name, compare.Values.FirstOrDefault())),
            TicketJqlOperator.Contains => Contains(name, compare.Values.FirstOrDefault()),
            TicketJqlOperator.In => In(name, compare.Values),
            TicketJqlOperator.NotIn => Negate(In(name, compare.Values)),
            TicketJqlOperator.GreaterThan => Compare(name, compare.Values.FirstOrDefault(), ExpressionType.GreaterThan),
            TicketJqlOperator.GreaterThanOrEqual => Compare(name, compare.Values.FirstOrDefault(), ExpressionType.GreaterThanOrEqual),
            TicketJqlOperator.LessThan => Compare(name, compare.Values.FirstOrDefault(), ExpressionType.LessThan),
            TicketJqlOperator.LessThanOrEqual => Compare(name, compare.Values.FirstOrDefault(), ExpressionType.LessThanOrEqual),
            _ => ticket => false
        };
    }

    private static Expression<Func<Ticket, bool>> Equal(string field, TicketJqlValue? value)
    {
        if (value == null)
        {
            return ticket => false;
        }

        return field switch
        {
            "id" when value.Guid is Guid id => ticket => ticket.Id == id,
            "number" => Text(value, text => ticket => ticket.Number == text),
            "subject" => Text(value, text => ticket => ticket.Subject == text),
            "description" => Text(value, text => ticket => ticket.Description == text),
            "requesterContact" => Text(value, text => ticket => ticket.RequesterContact == text),
            "priority" when value.EnumNumber is int priority => ticket => ticket.Priority == (TicketPriority)priority,
            "status" when value.Guid is Guid status => ticket => ticket.WorkflowStatusId == status,
            "assignee" when value.Guid is Guid assignee => ticket => ticket.AssignedAgentId == assignee,
            "requester" when value.Guid is Guid requester => ticket => ticket.RequesterUserId == requester,
            "project" when value.Guid is Guid project => ticket => ticket.ProjectId == project,
            "category" when value.Guid is Guid category => ticket => ticket.CategoryId == category,
            "queue" when value.Guid is Guid queue => ticket => ticket.WorkQueueId == queue,
            "organizationUnit" when value.Guid is Guid ou => ticket => ticket.OrganizationUnitId == ou,
            "channel" when value.EnumNumber is int channel => ticket => ticket.ChannelOrigin == (TicketChannelOrigin)channel,
            "sla" when value.EnumNumber is int sla => ticket => ticket.SlaStatus == (TicketSlaStatus)sla,
            "created" when value.Instant is DateTime created => ticket => ticket.CreationTime == created,
            "updated" when value.Instant is DateTime updated => ticket => ticket.LastModificationTime == updated,
            "responseDue" when value.Instant is DateTime responseDue => ticket => ticket.ResponseDueAt == responseDue,
            "resolutionDue" when value.Instant is DateTime resolutionDue => ticket => ticket.ResolutionDueAt == resolutionDue,
            "resolved" when value.Instant is DateTime resolved => ticket => ticket.ResolvedAt == resolved,
            "closed" when value.Instant is DateTime closed => ticket => ticket.ClosedAt == closed,
            "issueType" when value.Guid is Guid issueType => ticket => ticket.IssueTypeId == issueType,
            "parent" when value.Guid is Guid parent => ticket => ticket.ParentTicketId == parent,
            "epic" when value.Guid is Guid epic => ticket => ticket.ParentTicketId == epic,
            "labels" => Text(value, text => ticket => ticket.LabelNames != null && ticket.LabelNames.Contains(text)),
            "due" when value.Instant is DateTime due => ticket => ticket.DueDate == due,
            "sprint" when value.Guid is Guid sprint => ticket => ticket.SprintId == sprint,
            "storyPoints" when value.Number is decimal points => ticket => ticket.StoryPoints == points,
            "originalEstimate" when value.Number is decimal original => ticket => ticket.OriginalEstimateMinutes == (int)original,
            "remaining" when value.Number is decimal remaining => ticket => ticket.RemainingEstimateMinutes == (int)remaining,
            "timeSpent" when value.Number is decimal spent => ticket => ticket.TimeSpentMinutes == (int)spent,
            _ => ticket => false
        };
    }

    private static Expression<Func<Ticket, bool>> Contains(string field, TicketJqlValue? value)
    {
        var text = value?.Text ?? string.Empty;
        return field switch
        {
            "number" => ticket => ticket.Number.Contains(text),
            "subject" => ticket => ticket.Subject.Contains(text),
            "description" => ticket => ticket.Description.Contains(text),
            "requesterContact" => ticket => ticket.RequesterContact != null && ticket.RequesterContact.Contains(text),
            "labels" => ticket => ticket.LabelNames != null && ticket.LabelNames.Contains(text),
            _ => ticket => false
        };
    }

    private static Expression<Func<Ticket, bool>> In(string field, IReadOnlyList<TicketJqlValue> values)
    {
        if (values.Count == 0)
        {
            return ticket => false;
        }

        var ids = values.Where(value => value.Guid.HasValue).Select(value => value.Guid!.Value).ToList();
        var enums = values.Where(value => value.EnumNumber.HasValue).Select(value => value.EnumNumber!.Value).ToList();
        var texts = values.Select(value => value.Text ?? string.Empty).ToList();
        var numbers = values.Where(value => value.Number.HasValue).Select(value => value.Number!.Value).ToList();
        var whole = numbers.Select(number => (int)number).ToList();
        var instants = values.Where(value => value.Instant.HasValue).Select(value => value.Instant!.Value).ToList();
        return field switch
        {
            "id" => ticket => ids.Contains(ticket.Id),
            "number" => ticket => texts.Contains(ticket.Number),
            "subject" => ticket => texts.Contains(ticket.Subject),
            "description" => ticket => texts.Contains(ticket.Description),
            "requesterContact" => ticket => ticket.RequesterContact != null && texts.Contains(ticket.RequesterContact),
            "priority" => ticket => enums.Contains((int)ticket.Priority),
            "status" => ticket => ids.Contains(ticket.WorkflowStatusId),
            "assignee" => ticket => ticket.AssignedAgentId != null && ids.Contains(ticket.AssignedAgentId.Value),
            "requester" => ticket => ticket.RequesterUserId != null && ids.Contains(ticket.RequesterUserId.Value),
            "project" => ticket => ticket.ProjectId != null && ids.Contains(ticket.ProjectId.Value),
            "category" => ticket => ticket.CategoryId != null && ids.Contains(ticket.CategoryId.Value),
            "queue" => ticket => ticket.WorkQueueId != null && ids.Contains(ticket.WorkQueueId.Value),
            "organizationUnit" => ticket => ticket.OrganizationUnitId != null && ids.Contains(ticket.OrganizationUnitId.Value),
            "channel" => ticket => enums.Contains((int)ticket.ChannelOrigin),
            "sla" => ticket => enums.Contains((int)ticket.SlaStatus),
            "issueType" => ticket => ticket.IssueTypeId != null && ids.Contains(ticket.IssueTypeId.Value),
            "parent" => ticket => ticket.ParentTicketId != null && ids.Contains(ticket.ParentTicketId.Value),
            "epic" => ticket => ticket.ParentTicketId != null && ids.Contains(ticket.ParentTicketId.Value),
            "sprint" => ticket => ticket.SprintId != null && ids.Contains(ticket.SprintId.Value),
            "due" => ticket => ticket.DueDate != null && instants.Contains(ticket.DueDate.Value),
            "storyPoints" => ticket => ticket.StoryPoints != null && numbers.Contains(ticket.StoryPoints.Value),
            "originalEstimate" => ticket => ticket.OriginalEstimateMinutes != null && whole.Contains(ticket.OriginalEstimateMinutes.Value),
            "remaining" => ticket => ticket.RemainingEstimateMinutes != null && whole.Contains(ticket.RemainingEstimateMinutes.Value),
            "timeSpent" => ticket => whole.Contains(ticket.TimeSpentMinutes),
            "labels" => LabelIn(texts),
            _ => ticket => false
        };
    }

    private static Expression<Func<Ticket, bool>> Empty(string field, bool empty)
    {
        Expression<Func<Ticket, bool>> match = field switch
        {
            "number" => ticket => ticket.Number == string.Empty,
            "subject" => ticket => ticket.Subject == string.Empty,
            "description" => ticket => ticket.Description == string.Empty,
            "requesterContact" => ticket => ticket.RequesterContact == null || ticket.RequesterContact == string.Empty,
            "assignee" => ticket => ticket.AssignedAgentId == null,
            "requester" => ticket => ticket.RequesterUserId == null,
            "project" => ticket => ticket.ProjectId == null,
            "category" => ticket => ticket.CategoryId == null,
            "queue" => ticket => ticket.WorkQueueId == null,
            "organizationUnit" => ticket => ticket.OrganizationUnitId == null,
            "updated" => ticket => ticket.LastModificationTime == null,
            "responseDue" => ticket => ticket.ResponseDueAt == null,
            "resolutionDue" => ticket => ticket.ResolutionDueAt == null,
            "resolved" => ticket => ticket.ResolvedAt == null,
            "closed" => ticket => ticket.ClosedAt == null,
            "issueType" => ticket => ticket.IssueTypeId == null,
            "parent" => ticket => ticket.ParentTicketId == null,
            "epic" => ticket => ticket.ParentTicketId == null,
            "sprint" => ticket => ticket.SprintId == null,
            "due" => ticket => ticket.DueDate == null,
            "storyPoints" => ticket => ticket.StoryPoints == null,
            "originalEstimate" => ticket => ticket.OriginalEstimateMinutes == null,
            "remaining" => ticket => ticket.RemainingEstimateMinutes == null,
            "timeSpent" => ticket => ticket.TimeSpentMinutes == 0,
            "labels" => ticket => ticket.LabelNames == null || ticket.LabelNames == string.Empty,
            _ => ticket => false
        };
        return empty ? match : Negate(match);
    }

    private static Expression<Func<Ticket, bool>> Compare(string field, TicketJqlValue? value, ExpressionType kind)
    {
        if (value == null)
        {
            return ticket => false;
        }

        if (field == "priority" && value.EnumNumber is int priority)
        {
            return ComparePriority(priority, kind);
        }

        if (value.Number is decimal number)
        {
            var whole = (int)number;
            return field switch
            {
                "storyPoints" => CompareNullable(ticket => ticket.StoryPoints, number, kind),
                "originalEstimate" => CompareNullable(ticket => ticket.OriginalEstimateMinutes, whole, kind),
                "remaining" => CompareNullable(ticket => ticket.RemainingEstimateMinutes, whole, kind),
                "timeSpent" => CompareValue(ticket => ticket.TimeSpentMinutes, whole, kind),
                _ => ticket => false
            };
        }

        if (value.Instant is not DateTime moment)
        {
            return ticket => false;
        }

        return field switch
        {
            "created" => CompareDate(ticket => ticket.CreationTime, moment, kind),
            "updated" => CompareNullableDate(ticket => ticket.LastModificationTime, moment, kind),
            "responseDue" => CompareNullableDate(ticket => ticket.ResponseDueAt, moment, kind),
            "resolutionDue" => CompareNullableDate(ticket => ticket.ResolutionDueAt, moment, kind),
            "resolved" => CompareNullableDate(ticket => ticket.ResolvedAt, moment, kind),
            "closed" => CompareNullableDate(ticket => ticket.ClosedAt, moment, kind),
            "due" => CompareNullableDate(ticket => ticket.DueDate, moment, kind),
            _ => ticket => false
        };
    }

    private static Expression<Func<Ticket, bool>> LabelIn(IReadOnlyList<string> needles)
    {
        var ticket = Expression.Parameter(typeof(Ticket), "ticket");
        var names = Expression.Property(ticket, nameof(Ticket.LabelNames));
        Expression body = Expression.Constant(false);
        foreach (var needle in needles)
        {
            var contains = Expression.Call(names, StringContains, Expression.Constant(needle));
            body = Expression.OrElse(body, contains);
        }

        var notNull = Expression.NotEqual(names, Expression.Constant(null, typeof(string)));
        return Expression.Lambda<Func<Ticket, bool>>(Expression.AndAlso(notNull, body), ticket);
    }

    private static readonly MethodInfo StringContains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;

    private static Expression<Func<Ticket, bool>> CompareNullable<T>(Expression<Func<Ticket, T?>> selector, T probe, ExpressionType kind)
        where T : struct
    {
        var ticket = selector.Parameters[0];
        var hasValue = Expression.Property(selector.Body, nameof(Nullable<T>.HasValue));
        var actual = Expression.Property(selector.Body, nameof(Nullable<T>.Value));
        var body = Expression.AndAlso(hasValue, Expression.MakeBinary(kind, actual, Expression.Constant(probe)));
        return Expression.Lambda<Func<Ticket, bool>>(body, ticket);
    }

    private static Expression<Func<Ticket, bool>> CompareValue<T>(Expression<Func<Ticket, T>> selector, T probe, ExpressionType kind)
        where T : struct
    {
        var ticket = selector.Parameters[0];
        var body = Expression.MakeBinary(kind, selector.Body, Expression.Constant(probe));
        return Expression.Lambda<Func<Ticket, bool>>(body, ticket);
    }

    private static Expression<Func<Ticket, bool>> ComparePriority(int priority, ExpressionType kind)
    {
        var probe = (TicketPriority)priority;
        return kind switch
        {
            ExpressionType.GreaterThan => ticket => ticket.Priority > probe,
            ExpressionType.GreaterThanOrEqual => ticket => ticket.Priority >= probe,
            ExpressionType.LessThan => ticket => ticket.Priority < probe,
            _ => ticket => ticket.Priority <= probe
        };
    }

    private static Expression<Func<Ticket, bool>> CompareDate(Expression<Func<Ticket, DateTime>> selector, DateTime moment, ExpressionType kind)
    {
        var ticket = selector.Parameters[0];
        var body = Expression.MakeBinary(kind, selector.Body, Expression.Constant(moment));
        return Expression.Lambda<Func<Ticket, bool>>(body, ticket);
    }

    private static Expression<Func<Ticket, bool>> CompareNullableDate(Expression<Func<Ticket, DateTime?>> selector, DateTime moment, ExpressionType kind)
    {
        var ticket = selector.Parameters[0];
        var hasValue = Expression.Property(selector.Body, nameof(Nullable<DateTime>.HasValue));
        var actual = Expression.Property(selector.Body, nameof(Nullable<DateTime>.Value));
        var body = Expression.AndAlso(hasValue, Expression.MakeBinary(kind, actual, Expression.Constant(moment)));
        return Expression.Lambda<Func<Ticket, bool>>(body, ticket);
    }

    private static Expression<Func<Ticket, bool>> Text(TicketJqlValue value, Func<string, Expression<Func<Ticket, bool>>> factory) =>
        factory(value.Text ?? string.Empty);

    private static Expression<Func<Ticket, bool>> Negate(Expression<Func<Ticket, bool>> predicate)
    {
        var ticket = Expression.Parameter(typeof(Ticket), "ticket");
        var body = Expression.Not(Replace(predicate.Body, predicate.Parameters[0], ticket));
        return Expression.Lambda<Func<Ticket, bool>>(body, ticket);
    }

    private static Func<Expression<Func<Ticket, bool>>, Expression<Func<Ticket, bool>>, Expression<Func<Ticket, bool>>> Combine(Func<Expression, Expression, BinaryExpression> join)
    {
        return (left, right) =>
        {
            var ticket = Expression.Parameter(typeof(Ticket), "ticket");
            var body = join(
                Replace(left.Body, left.Parameters[0], ticket),
                Replace(right.Body, right.Parameters[0], ticket));
            return Expression.Lambda<Func<Ticket, bool>>(body, ticket);
        };
    }

    private static Expression Replace(Expression body, ParameterExpression from, ParameterExpression to) =>
        new Swap(from, to).Visit(body)!;

    private sealed class Swap : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public Swap(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : node;
    }
}
