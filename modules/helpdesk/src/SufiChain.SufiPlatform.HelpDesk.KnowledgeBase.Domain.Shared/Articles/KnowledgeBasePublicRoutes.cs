namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

public static class KnowledgeBasePublicRoutes
{
    public static string ProjectPublicAccessSettings(Guid projectId) =>
        $"/panel/admin/helpdesk/projects/{projectId}/settings?tab=public-access";

    public static string ProjectGeneralSettings(Guid projectId) =>
        $"/panel/admin/helpdesk/projects/{projectId}/settings?tab=general";

    public static string EditorSettings(Guid projectId, bool projectIsInactive) =>
        projectIsInactive ? ProjectGeneralSettings(projectId) : ProjectPublicAccessSettings(projectId);

    public static string CreateArticle() =>
        "/panel/helpdesk/kb/articles/create";

    public static string CreateArticle(Guid projectId) =>
        $"{CreateArticle()}?projectId={projectId}";
}

public static class KnowledgeBaseEditorProjects
{
    public static Guid? SelectCreateProject(IReadOnlyList<Guid> activeProjectIds, Guid? requestedProjectId)
    {
        if (requestedProjectId is Guid requested && activeProjectIds.Contains(requested))
        {
            return requested;
        }

        return activeProjectIds.Count == 0 ? null : activeProjectIds[0];
    }
}
