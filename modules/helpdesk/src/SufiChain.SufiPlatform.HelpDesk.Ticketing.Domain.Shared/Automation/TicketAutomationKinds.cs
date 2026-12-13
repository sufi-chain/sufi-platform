namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public enum TicketAutomationTriggerKind
{
    Created = 0,
    Transitioned = 1,
    FieldChanged = 2,
    Scheduled = 3
}

public enum TicketAutomationField
{
    Priority = 0,
    Assignee = 1,
    Subject = 2,
    Description = 3,
    WorkflowStatus = 4,
    Project = 5,
    Category = 6,
    Channel = 7,
    Requester = 8
}

public enum TicketAutomationOperator
{
    Equals = 0,
    NotEquals = 1,
    Contains = 2,
    IsEmpty = 3,
    IsNotEmpty = 4
}

public enum TicketAutomationActionKind
{
    Transition = 0,
    Assign = 1,
    Comment = 2,
    SetField = 3,
    Notify = 4
}

public enum TicketAutomationNotifyAudience
{
    Assignee = 0,
    Requester = 1,
    User = 2
}

public enum TicketAutomationRunOutcome
{
    Succeeded = 0,
    Skipped = 1,
    LoopGuarded = 2,
    Failed = 3
}
