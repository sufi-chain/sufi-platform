using Volo.Abp;

namespace SufiChain.SufiPlatform.HelpDesk.Projects;

public static class HelpDeskProjectKnowledgeBaseExtensions
{
    public static bool GetIsKnowledgeBasePublic(this HelpDeskProject project)
    {
        Check.NotNull(project, nameof(project));
        return project.IsKnowledgeBasePublic;
    }

    public static void SetIsKnowledgeBasePublic(this HelpDeskProject project, bool isPublic)
    {
        Check.NotNull(project, nameof(project));
        project.SetIsKnowledgeBasePublic(isPublic);
    }

    public static bool IsPublicKnowledgeBase(this HelpDeskProject project)
    {
        return project.IsActive && project.GetIsKnowledgeBasePublic();
    }
}
