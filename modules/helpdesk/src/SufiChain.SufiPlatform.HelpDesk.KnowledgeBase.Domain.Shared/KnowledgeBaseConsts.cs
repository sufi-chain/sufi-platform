using SufiChain.SufiPlatform.HelpDesk;

namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public static class KnowledgeBaseConsts
{
    public const string ModuleName = "SufiHelpDeskKnowledgeBase";
    public const int MaxProjectNameLength = 128;
    public const int MaxProjectDescriptionLength = 512;
    public const int MaxLanguageCodeLength = 16;
    public const int MaxLanguageDisplayNameLength = 64;
    public const int MaxWorkspaceNameLength = 128;
    public const int MaxWorkspacePurposeLength = 128;
    public const int MaxCategoryNameLength = 128;
    public const int MaxCategorySlugLength = 160;
    public static int CategoryNameMaximumLength => MaxCategoryNameLength;
    public static int CategorySlugMaximumLength => MaxCategorySlugLength;
    public const int MaxCategoryDescriptionLength = 512;
    public const int MaxArticleTitleLength = 256;
    public const int MaxArticleSlugLength = 200;
    public const int MaxCommitMessageLength = 512;
    public const int MaxGitCommitHashLength = 64;
    public const int MaxAuthorNameLength = 256;
    public const int MaxMetadataKeyLength = 128;
    public const int MaxMetadataValueLength = 512;
    public const int MaxAttachmentFileNameLength = 256;
    public const int MaxAttachmentMimeTypeLength = 128;
    public const int MaxArticleAttachmentCount = 20;
    public const string ArticleAttachmentEntityType = "SufiHelpDesk.KnowledgeBase.Article";
    public const string ArticleAttachmentStructureKey = HelpDeskConsts.AttachmentStructureKey;
    public const string ArticleAttachmentFolderPath = HelpDeskConsts.ArticleAttachmentFolderPath;
    public const string RagWorkspacePurpose = "RAG";
    public const string CategoryMenuContextType = "SufiHelpDesk.KnowledgeBase.Project";
    public const string CategoryMenuName = "Categories";
    public const string CategoryMenuItemName = "Category";
}
