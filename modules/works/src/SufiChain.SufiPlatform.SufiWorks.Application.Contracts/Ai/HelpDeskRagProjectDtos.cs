using SufiChain.SufiPlatform.Application.Dtos;

namespace SufiChain.SufiPlatform.SufiWorks.Ai;

public static class HelpDeskRagSourceNames
{
    public const string KnowledgeBase = "HelpDesk.KnowledgeBase";

    public const string DisplayNameKey = "RagSource:" + KnowledgeBase;
}

public class HelpDeskRagProjectDto : EntityDto<Guid>
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public string SourceName { get; set; } = HelpDeskRagSourceNames.KnowledgeBase;

    public bool IsRagReady { get; set; }

    public bool HasRagIndexingAssignment { get; set; }

    public Guid? RagIndexingHooshvareId { get; set; }

    /// <summary>
    /// Workspace that physically holds the project's KnowledgeBase vectors. Runtime RAG searches for a bound
    /// hooshvare target this workspace, not the hooshvare's chat workspace.
    /// </summary>
    public Guid? RagIndexingWorkspaceId { get; set; }

    public string? RagIndexingWorkspaceName { get; set; }

    /// <summary>
    /// True when the hooshvare the catalog was requested for has an enabled <c>HooshvareRagProjectBinding</c>
    /// to this project. This binding, together with the projectId vector filter, is the authorization.
    /// </summary>
    public bool IsBoundToHooshvare { get; set; }

    public string? ReadinessMessage { get; set; }
}

public class ValidateHelpDeskRagProjectsResultDto
{
    public List<Guid> ValidProjectIds { get; set; } = [];

    public List<HelpDeskRagProjectValidationDto> InvalidProjects { get; set; } = [];

    public bool IsValid => InvalidProjects.Count == 0;
}

public class HelpDeskRagProjectValidationDto
{
    public Guid ProjectId { get; set; }

    public string SourceName { get; set; } = HelpDeskRagSourceNames.KnowledgeBase;

    public string Code { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
