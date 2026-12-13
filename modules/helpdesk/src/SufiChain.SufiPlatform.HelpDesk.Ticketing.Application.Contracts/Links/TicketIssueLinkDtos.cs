namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Links;

public class TicketIssueLinkTypeDto
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string OutwardName { get; set; } = string.Empty;

    public string InwardName { get; set; } = string.Empty;

    public bool IsSystem { get; set; }

    public bool IsSymmetric { get; set; }
}

public class TicketIssueLinkDto
{
    public Guid Id { get; set; }

    public Guid LinkTypeId { get; set; }

    public string LinkTypeKey { get; set; } = string.Empty;

    public string OutwardName { get; set; } = string.Empty;

    public string InwardName { get; set; } = string.Empty;

    public bool IsSymmetric { get; set; }

    /// <summary>How <see cref="OtherTicketId"/> relates to the ticket that was queried.</summary>
    public TicketIssueLinkDirection Direction { get; set; }

    public Guid OtherTicketId { get; set; }

    public string OtherTicketNumber { get; set; } = string.Empty;

    public string OtherTicketSubject { get; set; } = string.Empty;
}

public class TicketIssueLinkCandidateDto
{
    public Guid Id { get; set; }

    public string Number { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;
}

public class SearchTicketIssueLinksInput
{
    public Guid TicketId { get; set; }

    public string? Query { get; set; }
}

public class AddTicketIssueLinkInput
{
    public Guid TicketId { get; set; }

    public Guid OtherTicketId { get; set; }

    public Guid LinkTypeId { get; set; }

    public TicketIssueLinkDirection Direction { get; set; }
}

public class CreateTicketIssueLinkTypeInput
{
    public string Key { get; set; } = string.Empty;

    public string OutwardName { get; set; } = string.Empty;

    public string InwardName { get; set; } = string.Empty;

    public bool IsSymmetric { get; set; }
}
