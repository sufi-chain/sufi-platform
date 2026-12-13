using System.ComponentModel.DataAnnotations;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public class SetHelpDeskProjectAiWorkspaceAssignmentDto
{
    public HelpDeskAiWorkspacePurpose Purpose { get; set; }

    [Required]
    public Guid HooshvareId { get; set; }
}
