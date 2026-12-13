using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

public class SubmitTicketTransitionInput
{
    public Guid ToStatusId { get; set; }

    public string? Comment { get; set; }

    public Dictionary<string, string?>? Fields { get; set; }
}

public class TicketTransitionFieldDto
{
    public string Name { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public bool IsRequired { get; set; }
}

public class TicketTransitionScreenDto
{
    public Guid ToStatusId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool RequireComment { get; set; }

    public Guid? FormDefinitionId { get; set; }

    public string? FormName { get; set; }

    public List<TicketTransitionFieldDto> Fields { get; set; } = [];
}

public class TicketSavedFilterDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsShared { get; set; }

    public bool IsOwner { get; set; }

    public string Query { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }

    public Guid? WorkflowStatusId { get; set; }

    public TicketPriority? Priority { get; set; }

    public Guid? OrganizationUnitId { get; set; }

    public Guid? WorkQueueId { get; set; }

    public Guid? AssigneeId { get; set; }

    public bool NoProjectOnly { get; set; }

    public TicketSlaStatus? SlaStatus { get; set; }

    public bool UnassignedOnly { get; set; }

    public bool WithoutSla { get; set; }

    public bool RequireSlaDue { get; set; }

    public string? Keyword { get; set; }

    public string? Number { get; set; }
}

public class SaveTicketSavedFilterInput
{
    public string Name { get; set; } = string.Empty;

    public bool IsShared { get; set; }

    public string? Query { get; set; }

    public Guid? ProjectId { get; set; }

    public Guid? WorkflowStatusId { get; set; }

    public TicketPriority? Priority { get; set; }

    public Guid? OrganizationUnitId { get; set; }

    public Guid? WorkQueueId { get; set; }

    public Guid? AssigneeId { get; set; }

    public bool NoProjectOnly { get; set; }

    public TicketSlaStatus? SlaStatus { get; set; }

    public bool UnassignedOnly { get; set; }

    public bool WithoutSla { get; set; }

    public bool RequireSlaDue { get; set; }

    public string? Keyword { get; set; }

    public string? Number { get; set; }
}

public class BulkEditTicketsInput
{
    public List<Guid> TicketIds { get; set; } = [];

    public Guid? ToStatusId { get; set; }

    public string? TransitionComment { get; set; }

    public Dictionary<string, string?>? TransitionFields { get; set; }

    public Guid? AssigneeId { get; set; }

    public TicketPriority? Priority { get; set; }

    public List<string>? AddLabels { get; set; }

    public List<string>? RemoveLabels { get; set; }
}

public class BulkEditTicketFailureDto
{
    public Guid TicketId { get; set; }

    public string ErrorCode { get; set; } = string.Empty;
}

public class BulkEditTicketsResultDto
{
    public int UpdatedCount { get; set; }

    public List<BulkEditTicketFailureDto> Failures { get; set; } = [];
}

public class TicketWatcherDto
{
    public Guid UserId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public bool IsCurrentUser { get; set; }
}
