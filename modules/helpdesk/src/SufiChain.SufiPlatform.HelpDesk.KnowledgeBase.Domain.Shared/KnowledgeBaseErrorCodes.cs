namespace SufiChain.SufiPlatform.HelpDesk.KnowledgeBase;

public static class KnowledgeBaseErrorCodes
{
    public const string Namespace = "SufiChain.SufiPlatform.HelpDesk.KnowledgeBase";
    public const string InvalidEvidenceRequest = Namespace + ":InvalidEvidenceRequest";
    public const string InvalidEvidenceOffset = Namespace + ":InvalidEvidenceOffset";
    public const string AutomatedPublishForbidden = Namespace + ":AutomatedPublishForbidden";
    public const string ArticleAlreadyPublished = Namespace + ":ArticleAlreadyPublished";
    public const string ArticleNotPublished = Namespace + ":ArticleNotPublished";
    public const string InvalidArticleSlug = Namespace + ":InvalidArticleSlug";
    public const string CategoryNameTooLong = Namespace + ":CategoryNameTooLong";
    public const string CategorySlugTooLong = Namespace + ":CategorySlugTooLong";
    public const string CannotUpdateArchivedArticle = Namespace + ":CannotUpdateArchivedArticle";
    public const string CannotAttachFileToArchivedArticle = Namespace + ":CannotAttachFileToArchivedArticle";
    public const string ArticleAttachmentAlreadyExists = Namespace + ":ArticleAttachmentAlreadyExists";
    public const string ArticleAttachmentNotFound = Namespace + ":ArticleAttachmentNotFound";
    public const string ArticleAttachmentLimitExceeded = Namespace + ":ArticleAttachmentLimitExceeded";
    public const string InvalidArticleAttachmentFileSize = Namespace + ":InvalidArticleAttachmentFileSize";
    public const string UnsupportedImportFileType = Namespace + ":UnsupportedImportFileType";
    public const string ArticleVersionMismatch = Namespace + ":ArticleVersionMismatch";
    public const string ArticleVersionNotFound = Namespace + ":ArticleVersionNotFound";
    public const string ProjectLanguageNotFound = Namespace + ":ProjectLanguageNotFound";
    public const string DuplicateArticleSlug = Namespace + ":DuplicateArticleSlug";
    public const string DuplicateProjectLanguage = Namespace + ":DuplicateProjectLanguage";
    public const string DefaultLanguageRequired = Namespace + ":DefaultLanguageRequired";
    public const string InvalidLanguageCode = Namespace + ":InvalidLanguageCode";
    public const string CannotRemoveLanguageWithArticles = Namespace + ":CannotRemoveLanguageWithArticles";
    public const string RagWorkspaceNotConfigured = Namespace + ":RagWorkspaceNotConfigured";
    public const string RagEmbeddingFailed = Namespace + ":RagEmbeddingFailed";
    public const string AiWorkspaceNotConfigured = Namespace + ":AiWorkspaceNotConfigured";
    public const string AiUnavailable = Namespace + ":AiUnavailable";
    public const string AiUsageLimitExceeded = Namespace + ":AiUsageLimitExceeded";
    public const string ArticleHooshvareFeatureDisabled = Namespace + ":ArticleHooshvareFeatureDisabled";
    public const string ArticleHooshvareNotSeeded = Namespace + ":ArticleHooshvareNotSeeded";
    public const string ArticleHooshvareNotBound = Namespace + ":ArticleHooshvareNotBound";
    /// <summary>A save or a staged edit must never replace the saved body with a blank one (HDK-08).</summary>
    public const string ArticleContentRequired = Namespace + ":ArticleContentRequired";
    public const string ProjectNotFound = "SufiHelpDesk:KB:ProjectNotFound";

    // Storage errors
    public const string ArticleContentNotFound = Namespace + ":ArticleContentNotFound";
    public const string UnsupportedRagSource = Namespace + ":UnsupportedRagSource";
    public const string HooshvareRequired = Namespace + ":HooshvareRequired";
    public const string StorageReadFailed = Namespace + ":StorageReadFailed";
    public const string StorageWriteFailed = Namespace + ":StorageWriteFailed";
    public const string StorageDeleteFailed = Namespace + ":StorageDeleteFailed";
    public const string StorageGitRepositoryInvalid = Namespace + ":StorageGitRepositoryInvalid";
    public const string StorageGitBranchInvalid = Namespace + ":StorageGitBranchInvalid";
    public const string StorageGitWorkingTreeDirty = Namespace + ":StorageGitWorkingTreeDirty";
    public const string StorageGitConflictDetected = Namespace + ":StorageGitConflictDetected";
    public const string StorageGitCommitFailed = Namespace + ":StorageGitCommitFailed";
}
