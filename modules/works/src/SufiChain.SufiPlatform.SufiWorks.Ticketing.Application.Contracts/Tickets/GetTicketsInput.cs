using SufiChain.SufiPlatform.SufiWorks.Ticketing.CustomFields;
using SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;
using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Tickets;

public class GetTicketsInput : PagedAndSortedResultRequestDto
{
    public Guid[]? WorkflowStatusIds { get; set; }
    public TicketPriority? Priority { get; set; }
    public Guid? OrganizationUnitId { get; set; }
    public Guid? WorkQueueId { get; set; }
    public Guid? AssigneeId { get; set; }
    public Guid? ProjectId { get; set; }

    /// <summary>When true, only tickets with no project. Ignored for a restricted project scope, which already omits those tickets.</summary>
    public bool NoProjectOnly { get; set; }
    public TicketSlaStatus? SlaStatus { get; set; }
    public bool UnassignedOnly { get; set; }
    public bool WithoutSla { get; set; }
    public bool RequireSlaDue { get; set; }
    public string? Keyword { get; set; }

    /// <summary>Ticket number contains this text. Does not match the subject.</summary>
    public string? Number { get; set; }

    public Guid? IssueTypeId { get; set; }

    public Guid? ParentTicketId { get; set; }

    public string? CustomFieldKey { get; set; }

    public string? CustomFieldText { get; set; }

    public decimal? CustomFieldNumeric { get; set; }

    public DateTime? CustomFieldDate { get; set; }

    public Guid? CustomFieldGuid { get; set; }

    public string? CustomFieldSortKey { get; set; }

    public TicketCustomFieldValueKind CustomFieldSortKind { get; set; }

    public bool CustomFieldSortDescending { get; set; }

    /// <summary>When set, only these tickets. An empty array matches nothing.</summary>
    public Guid[]? TicketIds { get; set; }

    /// <summary>Tickets whose due date is set and falls on or before this instant, including overdue tickets.</summary>
    public DateTime? DueOnOrBefore { get; set; }

    /// <summary>When set, only tickets in this sprint. Ignored when <see cref="BacklogOnly"/> is true.</summary>
    public Guid? SprintId { get; set; }

    /// <summary>Only tickets that are not in a sprint.</summary>
    public bool BacklogOnly { get; set; }
}

public class GetTeamQueueInput : PagedAndSortedResultRequestDto
{
    /// <summary>When true (default), only unclaimed tickets are returned.</summary>
    public bool UnassignedOnly { get; set; } = true;
    public Guid[]? WorkflowStatusIds { get; set; }
    public TicketPriority? Priority { get; set; }
    public TicketSlaStatus? SlaStatus { get; set; }
    public string? Keyword { get; set; }
}
