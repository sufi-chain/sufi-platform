using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Projects;
using SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Pages.Articles;

public partial class ArticleEditor
{
    private string? _publicArticleBase;

    private KBProjectListDto? EditorProject =>
        _projects.FirstOrDefault(project => string.Equals(project.Id.ToString(), _projectIdText, StringComparison.OrdinalIgnoreCase));

    private bool EditorArticleIsPublished =>
        !IsCreateMode && _article?.Status == ArticleStatus.Published;

    private bool EditorKnowledgeBaseIsLive =>
        VisibilityProject() is { IsActive: true, IsKnowledgeBasePublic: true };

    private bool ShowEditorPublicArticleLink =>
        GetVisibility() == ArticleVisibility.Public
        && EditorArticleIsPublished
        && EditorKnowledgeBaseIsLive
        && EditorLanguageIsOffered;

    private bool ShowEditorPublicAccessSettingsLink =>
        GetVisibility() == ArticleVisibility.Public && EditorArticleIsPublished && !EditorKnowledgeBaseIsLive;

    private string? EditorPublicArticleUrl
    {
        get
        {
            if (EditorProject == null
                || string.IsNullOrWhiteSpace(EditorProject.Slug)
                || string.IsNullOrWhiteSpace(_slug)
                || string.IsNullOrWhiteSpace(_languageCode))
            {
                return null;
            }

            return KnowledgeBasePublicBaseUrl.Article(_publicArticleBase, EditorProject.Slug, _languageCode, _slug);
        }
    }

    private bool EditorProjectIsInactive =>
        VisibilityProject() is { IsActive: false };

    private string? EditorProjectSettingsUrl =>
        VisibilityProjectId is Guid projectId
            ? KnowledgeBasePublicRoutes.EditorSettings(projectId, EditorProjectIsInactive)
            : null;

    private bool EditorLanguageIsOffered
    {
        get
        {
            var project = VisibilityProject();
            if (project == null || string.IsNullOrWhiteSpace(_languageCode))
            {
                return true;
            }

            return KnowledgeBaseOfferedLanguages.Offers(project.LanguageCodes, project.DefaultLanguage, _languageCode);
        }
    }

    private string EditorVisibilityHint
    {
        get
        {
            var project = VisibilityProject();
            var keys = KnowledgeBaseEditorVisibility.NoticeKeys(
                GetVisibility(),
                EditorArticleIsPublished,
                project?.IsActive,
                project?.IsKnowledgeBasePublic,
                EditorLanguageIsOffered);
            return string.Join(" ", keys.Select(key => L[key].ToString()));
        }
    }

    private Guid? VisibilityProjectId => _selectedProject?.Id ?? EditorProject?.Id;

    private EditorVisibilityProject? VisibilityProject()
    {
        if (_selectedProject != null)
        {
            return new EditorVisibilityProject(
                _selectedProject.IsActive,
                _selectedProject.IsKnowledgeBasePublic,
                _selectedProject.DefaultLanguage,
                _selectedProject.Languages.Select(language => language.LanguageCode).ToList());
        }

        if (EditorProject != null)
        {
            return new EditorVisibilityProject(
                EditorProject.IsActive,
                EditorProject.IsKnowledgeBasePublic,
                EditorProject.DefaultLanguage,
                EditorProject.Languages.Select(language => language.LanguageCode).ToList());
        }

        return null;
    }

    private sealed record EditorVisibilityProject(
        bool IsActive,
        bool IsKnowledgeBasePublic,
        string DefaultLanguage,
        IReadOnlyList<string> LanguageCodes);
}
