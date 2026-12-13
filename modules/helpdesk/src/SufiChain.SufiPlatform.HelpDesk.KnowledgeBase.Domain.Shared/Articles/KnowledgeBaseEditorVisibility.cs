namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Articles;

/// <summary>
/// Editor hint keys for whether visitors would see the article being edited.
/// </summary>
public static class KnowledgeBaseEditorVisibility
{
    public const string HiddenFromPublicSite = "KnowledgeBase:ArticleHiddenFromPublicSite";
    public const string VisibleAfterPublish = "KnowledgeBase:ArticleVisibleAfterPublish";
    public const string VisibleAfterPublishAndPublic = "KnowledgeBase:ArticleVisibleAfterPublishAndPublic";
    public const string VisibleOnSite = "KnowledgeBase:ArticleVisibleOnSite";
    public const string KnowledgeBaseNotPublic = "KnowledgeBase:ArticlePublicButKnowledgeBaseNot";
    public const string ProjectInactive = "KnowledgeBase:ArticleHiddenWhileProjectInactive";
    public const string LanguageNotOffered = "KnowledgeBase:ArticleLanguageNotOffered";

    public static IReadOnlyList<string> NoticeKeys(
        ArticleVisibility visibility,
        bool isPublished,
        bool? projectIsActive,
        bool? projectIsKnowledgeBasePublic,
        bool languageIsOffered)
    {
        if (visibility != ArticleVisibility.Public)
        {
            return [HiddenFromPublicSite];
        }

        var notices = new List<string>();
        if (projectIsActive == false)
        {
            notices.Add(ProjectInactive);
        }
        else if (projectIsKnowledgeBasePublic != true)
        {
            notices.Add(isPublished ? KnowledgeBaseNotPublic : VisibleAfterPublishAndPublic);
        }
        else if (!isPublished)
        {
            notices.Add(VisibleAfterPublish);
        }
        else if (!languageIsOffered)
        {
            notices.Add(LanguageNotOffered);
        }
        else
        {
            notices.Add(VisibleOnSite);
        }

        if (!languageIsOffered && notices[0] != LanguageNotOffered)
        {
            notices.Add(LanguageNotOffered);
        }

        return notices;
    }
}
