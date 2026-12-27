namespace SufiChain.SufiPlatform.SufiWorks.Projects;

public class HelpDeskProjectAiWorkspaceAssignmentDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public HelpDeskAiWorkspacePurpose Purpose { get; set; }
    public Guid HooshvareId { get; set; }
    public string HooshvareName { get; set; } = string.Empty;
    public Guid WorkspaceId { get; set; }

    /// <summary>Display-only label resolved from the hooshvare workspace id.</summary>
    public string? WorkspaceName { get; set; }
}
