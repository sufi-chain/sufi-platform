namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Workflows;

public class TicketWorkflowDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }

    public bool IsDefault { get; set; }

    public TicketWorkflowTemplateKind TemplateKind { get; set; }

    public List<TicketWorkflowStatusDto> Statuses { get; set; } = [];

    public List<TicketWorkflowTransitionDto> Transitions { get; set; } = [];
}

public class TicketWorkflowStatusDto
{
    public Guid Id { get; set; }

    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? NameFa { get; set; }

    public string? NameEn { get; set; }

    public string? NameAr { get; set; }

    public string? NameEs { get; set; }

    public string Color { get; set; } = "#64748b";

    public int SortOrder { get; set; }

    public bool IsInitial { get; set; }

    public bool IsFinal { get; set; }

    public bool IsCancelled { get; set; }

    public bool PausesSla { get; set; }

    public bool StopsSla { get; set; }

    public bool ShowOnPortal { get; set; }

    public TicketWorkflowStatusCategory Category { get; set; }

    public string PortalLabel { get; set; } = string.Empty;

    public string? PortalFa { get; set; }

    public string? PortalEn { get; set; }

    public string? PortalAr { get; set; }

    public string? PortalEs { get; set; }
}

public class TicketWorkflowTransitionDto
{
    public Guid Id { get; set; }

    public Guid? FromStatusId { get; set; }

    public Guid ToStatusId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? RequiredPermission { get; set; }

    public Guid? FormDefinitionId { get; set; }

    public bool RequireComment { get; set; }
}

public class TicketWorkflowStatusOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Color { get; set; } = "#64748b";

    public Guid WorkflowId { get; set; }

    public string WorkflowName { get; set; } = string.Empty;

    public bool ShowOnPortal { get; set; }
}

public class SaveTicketWorkflowInput
{
    public string Name { get; set; } = string.Empty;

    public Guid? ProjectId { get; set; }

    public bool IsDefault { get; set; }
}

public class SaveTicketWorkflowStatusInput
{
    public string? Key { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? NameFa { get; set; }

    public string? NameEn { get; set; }

    public string? NameAr { get; set; }

    public string? NameEs { get; set; }

    public string Color { get; set; } = "#64748b";

    public int SortOrder { get; set; }

    public bool IsInitial { get; set; }

    public bool IsFinal { get; set; }

    public bool IsCancelled { get; set; }

    public bool PausesSla { get; set; }

    public bool StopsSla { get; set; }

    public bool ShowOnPortal { get; set; } = true;

    public TicketWorkflowStatusCategory Category { get; set; } = TicketWorkflowStatusCategory.ToDo;

    public string? PortalFa { get; set; }

    public string? PortalEn { get; set; }

    public string? PortalAr { get; set; }

    public string? PortalEs { get; set; }
}

public class SaveTicketWorkflowTransitionInput
{
    public Guid? FromStatusId { get; set; }

    public Guid ToStatusId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? RequiredPermission { get; set; }

    public Guid? FormDefinitionId { get; set; }

    public bool RequireComment { get; set; }
}

public class MoveTicketsFromStatusInput
{
    public Guid ToStatusId { get; set; }
}

public class CopyTicketWorkflowToProjectInput
{
    public Guid ProjectId { get; set; }
}

public class TicketTransitionFormOptionDto
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;
}
