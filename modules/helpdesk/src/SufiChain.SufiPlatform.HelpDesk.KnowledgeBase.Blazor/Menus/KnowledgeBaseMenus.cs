namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase.Blazor.Menus;

public static class KnowledgeBaseMenus
{
    public const string HelpDesk = "SufiHelpDesk";
    public const string GroupName = HelpDesk + ".KnowledgeBase";
    public const string Articles = GroupName + ".Articles";
    public const string ArticleCreate = Articles + ".Create";
    public const string IndexingStatus = GroupName + ".IndexingStatus";
    public const string ImportReview = GroupName + ".ImportReview";

    // Host-only Platform Guide navigation (categories > menus), driven by the
    // seeded host guide project so onboarding and authenticated Q&A share one KB.
    public const string PlatformGuide = GroupName + ".PlatformGuide";
    public const string PlatformGuideCategories = PlatformGuide + ".Categories";
    public const string PlatformGuideCategoryPrefix = PlatformGuideCategories + ".";
 }

