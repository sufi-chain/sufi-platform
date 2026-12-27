using Volo.Abp.Caching;

namespace SufiChain.SufiPlatform.SufiWorks.Projects;

[CacheName("HelpDeskProjectAiWorkspaceAssignments")]
public class HelpDeskProjectAiWorkspaceAssignmentCacheItem
{
    public Dictionary<HelpDeskAiWorkspacePurpose, HelpDeskAiAssignmentReferenceCacheItem> Assignments { get; set; } = new();

    public static string CalculateCacheKey(Guid? tenantId, Guid projectId)
    {
        return $"{tenantId?.ToString("N") ?? "host"}:{projectId:N}";
    }
}

public class HelpDeskAiAssignmentReferenceCacheItem
{
    public Guid HooshvareId { get; set; }

    public string HooshvareName { get; set; } = string.Empty;

    public static HelpDeskAiAssignmentReferenceCacheItem FromAssignment(ProjectAiWorkspaceAssignment assignment)
    {
        return new HelpDeskAiAssignmentReferenceCacheItem
        {
            HooshvareId = assignment.HooshvareId,
            HooshvareName = assignment.HooshvareName
        };
    }
}
