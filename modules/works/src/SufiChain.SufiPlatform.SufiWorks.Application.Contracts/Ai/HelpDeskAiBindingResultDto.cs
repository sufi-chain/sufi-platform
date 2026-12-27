namespace SufiChain.SufiPlatform.SufiWorks.Ai;

public enum HelpDeskAiBindingSource
{
    Missing = 0,
    Project = 1,
    ProjectDefault = 2,
    Tenant = 3,
    TenantDefault = 4,
    Inbox = 5
}

public enum HelpDeskAiBindingReadiness
{
    Ready = 0,
    MissingAssignment = 1,
    MissingHooshvare = 2,
    MissingWorkspace = 3
}

public class HelpDeskAiBindingResultDto
{
    public Guid? ProjectId { get; set; }

    public HelpDeskAiWorkspacePurpose Purpose { get; set; }

    public Guid? HooshvareId { get; set; }

    public string HooshvareName { get; set; } = string.Empty;

    /// <summary>Display-only label resolved from <see cref="WorkspaceId"/>.</summary>
    public string WorkspaceName { get; set; } = string.Empty;

    public Guid WorkspaceId { get; set; }

    public HelpDeskAiBindingSource Source { get; set; }

    public HelpDeskAiBindingReadiness Readiness { get; set; }

    public string? AssignmentValue { get; set; }

    public bool IsReady => Readiness == HelpDeskAiBindingReadiness.Ready;
}
