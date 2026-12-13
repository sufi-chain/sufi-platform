namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Search;

public sealed class TicketJqlField
{
    public TicketJqlField(string name, TicketJqlValueDomain domain, bool nullable, params string[] aliases)
    {
        Name = name;
        Domain = domain;
        Nullable = nullable;
        Aliases = aliases;
    }

    public string Name { get; }

    public TicketJqlValueDomain Domain { get; }

    public bool Nullable { get; }

    public IReadOnlyList<string> Aliases { get; }

    public bool Allows(TicketJqlOperator op)
    {
        var text = Domain == TicketJqlValueDomain.String;
        var ordered = Domain is TicketJqlValueDomain.DateTime or TicketJqlValueDomain.Priority
            or TicketJqlValueDomain.Number or TicketJqlValueDomain.Duration;
        return op switch
        {
            TicketJqlOperator.Contains => text,
            TicketJqlOperator.GreaterThan or TicketJqlOperator.GreaterThanOrEqual
                or TicketJqlOperator.LessThan or TicketJqlOperator.LessThanOrEqual => ordered,
            TicketJqlOperator.IsEmpty or TicketJqlOperator.IsNotEmpty => Nullable || text,
            _ => true
        };
    }
}

public static class TicketJqlFieldCatalog
{
    private static readonly TicketJqlField[] Fields =
    [
        new("id", TicketJqlValueDomain.Guid, false),
        new("number", TicketJqlValueDomain.String, false),
        new("subject", TicketJqlValueDomain.String, false, "summary"),
        new("description", TicketJqlValueDomain.String, false),
        new("priority", TicketJqlValueDomain.Priority, false),
        new("status", TicketJqlValueDomain.Status, false, "workflowStatus"),
        new("assignee", TicketJqlValueDomain.Guid, true, "assignedAgent"),
        new("requester", TicketJqlValueDomain.Guid, true, "reporter"),
        new("requesterContact", TicketJqlValueDomain.String, true),
        new("project", TicketJqlValueDomain.Guid, true),
        new("category", TicketJqlValueDomain.Guid, true),
        new("queue", TicketJqlValueDomain.Guid, true, "workQueue"),
        new("organizationUnit", TicketJqlValueDomain.Guid, true, "ou"),
        new("channel", TicketJqlValueDomain.Channel, false),
        new("sla", TicketJqlValueDomain.Sla, false, "slaStatus"),
        new("created", TicketJqlValueDomain.DateTime, false, "creationTime"),
        new("updated", TicketJqlValueDomain.DateTime, true, "lastModificationTime"),
        new("responseDue", TicketJqlValueDomain.DateTime, true),
        new("resolutionDue", TicketJqlValueDomain.DateTime, true),
        new("resolved", TicketJqlValueDomain.DateTime, true, "resolvedAt"),
        new("closed", TicketJqlValueDomain.DateTime, true, "closedAt"),
        new("issueType", TicketJqlValueDomain.IssueType, true, "issuetype", "type"),
        new("parent", TicketJqlValueDomain.Guid, true, "parentTicket"),
        new("epic", TicketJqlValueDomain.Guid, true, "epicLink"),
        new("labels", TicketJqlValueDomain.String, true, "label"),
        new("due", TicketJqlValueDomain.DateTime, true, "dueDate"),
        new("sprint", TicketJqlValueDomain.Guid, true),
        new("storyPoints", TicketJqlValueDomain.Number, true, "points"),
        new("originalEstimate", TicketJqlValueDomain.Duration, true, "timeoriginalestimate"),
        new("remaining", TicketJqlValueDomain.Duration, true, "remainingEstimate", "timeestimate"),
        new("timeSpent", TicketJqlValueDomain.Duration, true, "timespent"),
        new("issueLinkType", TicketJqlValueDomain.LinkType, true, "linkType"),
        new("linkedTicket", TicketJqlValueDomain.Guid, true, "linkedIssue")
    ];

    public static IReadOnlyList<TicketJqlField> All => Fields;

    public static TicketJqlField? Find(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        foreach (var field in Fields)
        {
            if (string.Equals(field.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return field;
            }

            foreach (var alias in field.Aliases)
            {
                if (string.Equals(alias, name, StringComparison.OrdinalIgnoreCase))
                {
                    return field;
                }
            }
        }

        return null;
    }

    public static string OperatorText(TicketJqlOperator op) => op switch
    {
        TicketJqlOperator.Equal => "=",
        TicketJqlOperator.NotEqual => "!=",
        TicketJqlOperator.Contains => "~",
        TicketJqlOperator.GreaterThan => ">",
        TicketJqlOperator.GreaterThanOrEqual => ">=",
        TicketJqlOperator.LessThan => "<",
        TicketJqlOperator.LessThanOrEqual => "<=",
        TicketJqlOperator.In => "IN",
        TicketJqlOperator.NotIn => "NOT IN",
        TicketJqlOperator.IsEmpty => "IS EMPTY",
        TicketJqlOperator.IsNotEmpty => "IS NOT EMPTY",
        _ => op.ToString()
    };
}
